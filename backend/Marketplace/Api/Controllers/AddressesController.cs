using System.Security.Claims;
using Marketplace.Api.Dtos;
using Marketplace.Domain;
using Marketplace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>
/// The caller's saved delivery addresses.
/// </summary>
/// <remarks>
/// Present because checkout must deliver somewhere and that somewhere must be verifiably the
/// buyer's own — otherwise a caller could post an order to another user's address by id. Every
/// operation is scoped to the token's subject; there is no way to read or write anyone else's.
/// </remarks>
[ApiController]
[Route("api/addresses")]
[Authorize(AuthenticationSchemes = MarketplaceStartup.BearerScheme)]
public sealed class AddressesController : ControllerBase
{
    private readonly IAddressService addresses;

    public AddressesController(IAddressService addresses)
    {
        this.addresses = addresses;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AddressDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AddressDto>>> List(CancellationToken cancellationToken) =>
        Ok(await addresses.GetAsync(CurrentUserId(), cancellationToken));

    [HttpPost]
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AddressDto>> Create(
        [FromBody] SaveAddressRequest request, CancellationToken cancellationToken)
    {
        var address = await addresses.CreateAsync(request, CurrentUserId(), cancellationToken);

        return StatusCode(StatusCodes.Status201Created, address);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AddressDto>> Update(
        long id, [FromBody] SaveAddressRequest request, CancellationToken cancellationToken) =>
        Ok(await addresses.UpdateAsync(id, request, CurrentUserId(), cancellationToken));

    /// <summary>
    /// Removes an address. Orders that used it are unaffected: they copied the values.
    /// </summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await addresses.DeleteAsync(id, CurrentUserId(), cancellationToken);

        return NoContent();
    }

    private Guid CurrentUserId()
    {
        var subject = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new ForbiddenException("The access token does not identify a user.");
    }
}
