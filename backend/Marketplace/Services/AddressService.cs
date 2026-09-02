using System.Linq.Expressions;
using Marketplace.Api.Dtos;
using Marketplace.Data;
using Marketplace.Domain;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Services;

/// <summary>
/// A user's saved delivery addresses.
/// </summary>
/// <remarks>
/// Present because checkout needs somewhere to deliver to and the address must be verifiably the
/// buyer's own. Orders copy the values rather than referencing the row, so editing or deleting an
/// address here never changes where a placed order was sent.
/// </remarks>
public interface IAddressService
{
    Task<IReadOnlyList<AddressDto>> GetAsync(Guid userId, CancellationToken ct = default);
    Task<AddressDto> CreateAsync(SaveAddressRequest request, Guid userId, CancellationToken ct = default);
    Task<AddressDto> UpdateAsync(long addressId, SaveAddressRequest request, Guid userId, CancellationToken ct = default);
    Task DeleteAsync(long addressId, Guid userId, CancellationToken ct = default);
}

/// <inheritdoc />
public sealed class AddressService : IAddressService
{
    private readonly MarketplaceDbContext db;

    public AddressService(MarketplaceDbContext db)
    {
        this.db = db;
    }

    private static readonly Expression<Func<Address, AddressDto>> Projection = a => new AddressDto
    {
        Id = a.AddressId,
        RecipientName = a.RecipientName,
        PhoneNumber = a.PhoneNumber,
        AddressLine1 = a.AddressLine1,
        AddressLine2 = a.AddressLine2,
        City = a.City,
        District = a.District,
        PostalCode = a.PostalCode,
        IsDefault = a.IsDefault,
    };

    public async Task<IReadOnlyList<AddressDto>> GetAsync(Guid userId, CancellationToken ct = default) =>
        await db.Addresses.AsNoTracking()
            .Where(a => a.UserId == userId && a.DeletedAt == null)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.AddressId)
            .Select(Projection)
            .ToListAsync(ct);

    public async Task<AddressDto> CreateAsync(
        SaveAddressRequest request, Guid userId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var isFirst = !await db.Addresses.AnyAsync(a => a.UserId == userId && a.DeletedAt == null, ct);

        var address = new Address
        {
            UserId = userId,
            RecipientName = request.RecipientName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = Trimmed(request.AddressLine2),
            City = request.City.Trim(),
            District = Trimmed(request.District),
            PostalCode = Trimmed(request.PostalCode),

            // The first address a user saves is their default whether they asked or not -
            // otherwise checkout has nothing to preselect.
            IsDefault = request.IsDefault || isFirst,
            CreatedAt = DateTime.UtcNow,
        };

        if (address.IsDefault)
        {
            await ClearDefaultAsync(userId, exceptAddressId: null, ct);
        }

        db.Addresses.Add(address);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return (await GetOneAsync(address.AddressId, userId, ct))!;
    }

    public async Task<AddressDto> UpdateAsync(
        long addressId, SaveAddressRequest request, Guid userId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var address = await RequireOwnedAsync(addressId, userId, ct);

        address.RecipientName = request.RecipientName.Trim();
        address.PhoneNumber = request.PhoneNumber.Trim();
        address.AddressLine1 = request.AddressLine1.Trim();
        address.AddressLine2 = Trimmed(request.AddressLine2);
        address.City = request.City.Trim();
        address.District = Trimmed(request.District);
        address.PostalCode = Trimmed(request.PostalCode);
        address.UpdatedAt = DateTime.UtcNow;

        if (request.IsDefault && !address.IsDefault)
        {
            // UX_MktAddress_Default is a filtered unique index, so the old default has to go
            // before the new one is set or the write is rejected.
            await ClearDefaultAsync(userId, exceptAddressId: addressId, ct);
            address.IsDefault = true;
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return (await GetOneAsync(addressId, userId, ct))!;
    }

    public async Task DeleteAsync(long addressId, Guid userId, CancellationToken ct = default)
    {
        var address = await RequireOwnedAsync(addressId, userId, ct);

        // Soft delete. Orders copied the values, so nothing breaks, but keeping the row means a
        // user's history of where they shipped stays intelligible.
        address.DeletedAt = DateTime.UtcNow;
        address.IsDefault = false;

        await db.SaveChangesAsync(ct);
    }

    private async Task<AddressDto?> GetOneAsync(long addressId, Guid userId, CancellationToken ct) =>
        await db.Addresses.AsNoTracking()
            .Where(a => a.AddressId == addressId && a.UserId == userId && a.DeletedAt == null)
            .Select(Projection)
            .FirstOrDefaultAsync(ct);

    private async Task<Address> RequireOwnedAsync(long addressId, Guid userId, CancellationToken ct)
    {
        var address = await db.Addresses
            .FirstOrDefaultAsync(a => a.AddressId == addressId && a.DeletedAt == null, ct)
            ?? throw new NotFoundException("Address", addressId);

        if (address.UserId != userId)
        {
            throw new ForbiddenException("That address belongs to another user.");
        }

        return address;
    }

    private Task ClearDefaultAsync(Guid userId, long? exceptAddressId, CancellationToken ct) =>
        db.Addresses
            .Where(a => a.UserId == userId
                        && a.IsDefault
                        && a.DeletedAt == null
                        && (exceptAddressId == null || a.AddressId != exceptAddressId))
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.IsDefault, false), ct);

    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
