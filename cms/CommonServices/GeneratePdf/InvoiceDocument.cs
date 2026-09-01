//using DapperCrud.Logs;
//using QuestPDF.Drawing;
//using QuestPDF.Fluent;
//using QuestPDF.Helpers;
//using QuestPDF.Infrastructure;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace CommonServices.GeneratePdf
//{
//    public class InvoiceDocument : IDocument
//    {
//        //    public InvoiceModel Model { get; }

//        //    public InvoiceDocument(InvoiceModel model)
//        //    {
//        //        Model = model;
//        //    }

//        //    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

//        //    public void Compose(IDocumentContainer container)
//        //    {
//        //        container
//        //            .Page(page =>
//        //            {
//        //                page.PageColor("#FFFDFA");
//        //                page.Margin(50);

//        //                page.Header().Element(ComposeHeader);
//        //                page.Content().Element(ComposeContent);

//        //                page.Footer().AlignCenter().Text(text =>
//        //                {
//        //                    text.CurrentPageNumber();
//        //                    text.Span(" / ");
//        //                    text.TotalPages();
//        //                });
//        //            });
//        //    }
//        //    void ComposeHeader(IContainer container)
//        //    {

//        //        byte[] imageData = File.ReadAllBytes(Model.FilePath + Model.Logo);
//        //        container.Row(row =>
//        //        {
//        //            row.RelativeItem().Column(Column =>
//        //            {
//        //                Column
//        //                    .Item().Text($"Order Id #{Model.InvoiceNumber}")
//        //                    .FontSize(20).SemiBold().FontColor(Colors.Blue.Medium);

//        //                Column.Item().Text(text =>
//        //                {
//        //                    text.Span("Issue Date: ").FontSize(12);
//        //                    text.Span($"{Model.IssueDate:d}").FontSize(12).SemiBold();
//        //                });
//        //                Column.Item().Text(text =>
//        //                {
//        //                    text.Span("Delivery Date: ").FontSize(12); 
//        //                    text.Span($"{Model.DeliveryDate:d}").FontSize(12).SemiBold(); ;
//        //                });
//        //            });

//        //            row.ConstantItem(150).Height(90).Image(imageData);
//        //        });
//        //    }
//        //    void ComposeContent(IContainer container)
//        //    {
//        //        container.PaddingVertical(0).Column(column =>
//        //        {
//        //            column.Item().PaddingBottom(3).LineHorizontal(1).LineColor(Colors.Grey.Medium);
//        //            column.Item().PaddingBottom(15);
//        //            column.Spacing(20);

//        //            column.Item().Row(row =>
//        //            {
//        //                row.RelativeItem().Component(new AddressComponent("From", Model.SellerAddress));
//        //                row.ConstantItem(50);
//        //                row.RelativeItem().Component(new AddressComponent("For", Model.CustomerAddress));
//        //            });
//        //            column.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);
//        //            column.Item().PaddingTop(25);
//        //            column.Spacing(40);
//        //            column.Item().Background("#FFFDFA").Element(ComposeTable);

//        //            var totalPrice = Model.Items.Sum(x => (x.Price + x.lensPrice) * x.Quantity);
//        //            column.Spacing(5);
//        //            column.Item().PaddingTop(-5).PaddingRight(5).AlignRight().Text($"Sub Total: {Model.Currency} {totalPrice}").LineHeight(2);
//        //            column.Item().PaddingTop(-5).PaddingRight(5).AlignRight().Text($"Discount: {Model.Currency} {Model.Discount}");

//        //            column.Item().PaddingRight(5).AlignRight().Text($"Delivery Charge: {Model.Currency} {Model.DeliverCharge}");

//        //            totalPrice = (totalPrice - Model.Discount) + Model.DeliverCharge;

//        //            column.Item().PaddingRight(5).AlignRight().Text($"Grand Total : {Model.Currency} {totalPrice}").SemiBold();

//        //            if (!string.IsNullOrWhiteSpace(Model.Comments))
//        //                column.Item().PaddingTop(25).Element(ComposeComments);
//        //        });
//        //    }
//        //    void ComposeTable(IContainer container)
//        //    {
//        //        var headerStyle = TextStyle.Default.FontSize(10);
//        //        container.Table(table =>
//        //        {

//        //            table.ColumnsDefinition(columns =>
//        //            {

//        //                columns.ConstantColumn(40);
//        //                columns.RelativeColumn(2);
//        //                columns.RelativeColumn();
//        //                columns.RelativeColumn();
//        //                columns.RelativeColumn();
//        //                columns.RelativeColumn();
//        //            });

//        //            table.Header(header =>
//        //            {
//        //                header.Cell().ColumnSpan(6);
//        //                header.Cell().ColumnSpan(6);
//        //                header.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).AlignCenter().Text("#");
//        //                header.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).AlignCenter().Text("Product").Style(headerStyle);
//        //                header.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).AlignCenter().Text("Quantity").Style(headerStyle);
//        //                header.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).AlignCenter().Text("Unit Price").Style(headerStyle);
//        //                header.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).AlignCenter().Text("Lens Price").Style(headerStyle);
//        //                header.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).AlignCenter().Text("Total").Style(headerStyle);
//        //            });

//        //            foreach (var item in Model.Items)
//        //            {
//        //                table.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).Element(CellStyle).Text((Model.Items.IndexOf(item) + 1).ToString()).Style(headerStyle); ;
//        //                table.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).Element(CellStyle).Text(item.Name).Style(headerStyle);
//        //                table.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).Element(CellStyle).AlignRight().Text(item.Quantity.ToString()).Style(headerStyle); ;
//        //                table.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).Element(CellStyle).AlignRight().Text($"{Model.Currency} {item.Price}").Style(headerStyle); 
//        //                table.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).Element(CellStyle).AlignRight().Text($"{Model.Currency} {item.lensPrice}").Style(headerStyle);
//        //                table.Cell().Border(1).BorderColor(Colors.Grey.Medium).PaddingLeft(5).PaddingRight(5).Element(CellStyle).AlignRight().Text($"{Model.Currency} {(item.Price + item.lensPrice) * item.Quantity}").Style(headerStyle);

//        //                static IContainer CellStyle(IContainer container) => container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
//        //            }
//        //        });
//        //    }

//        //    void ComposeComments(IContainer container)
//        //    {
//        //        container.ShowEntire().Background(Colors.Grey.Lighten3).Padding(10).Column(column =>
//        //        {
//        //            column.Spacing(5);
//        //            //column.Item().Text("Comments").FontSize(14).SemiBold();
//        //            column.Item().Text(Model.Comments);
//        //        });
//        //    }
//        //}
//        //public class AddressComponent : IComponent
//        //{
//        //    private string Title { get; }
//        //    private Address Address { get; }

//        //    public AddressComponent(string title, Address address)
//        //    {
//        //        Title = title;
//        //        Address = address;
//        //    }

//        //    public void Compose(IContainer container)
//        //    {
//        //        container.ShowEntire().Column(column =>
//        //        {
//        //            column.Spacing(2);

//        //            column.Item().Text(Title).SemiBold();
//        //            column.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Grey.Medium);

//        //            column.Item().Text(Address.CompanyName).FontSize(11);
//        //            column.Item().Text(Address.Street).FontSize(11); 
//        //            column.Item().Text($"{Address.City}, {Address.State}").FontSize(11);
//        //            column.Item().Text(Address.Email).FontSize(11);
//        //            column.Item().Text(Address.Phone).FontSize(11);
//        //        });

//        //    }
//        //}
//    }
//}
