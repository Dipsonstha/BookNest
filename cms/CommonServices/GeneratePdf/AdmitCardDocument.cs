using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using System.Linq;

namespace CommonServices.GeneratePdf
{
    public class AdmitCardModel
    {
        public string OrganizationName { get; set; }
        public string OrganizationAddress { get; set; }
        public string OrganizationPhone { get; set; }
        public string OrganizationEmail { get; set; }
        public string UniversityLogoFullPath { get; set; }
        public string SignatureFullPath { get; set; }
        public string StudentPhotoFullPath { get; set; }
        public string ApplicationNo { get; set; }
        public string StudentName { get; set; }
        public string StudentEmail { get; set; }
        public string StudentPhone { get; set; }
        public string CourseName { get; set; }
        public DateTime AdmitCardDateTime { get; set; }
        public string Venue { get; set; }
    }

    public class AdmitCardDocument : IDocument
    {
        private readonly AdmitCardModel model;

        private static readonly string[] Instructions =
        {
            "Report to the venue at least 30 minutes before the examination time.",
            "Carry a valid government-issued photo ID along with this admit card.",
            "Electronic devices, calculators, and study materials are strictly prohibited.",
            "Follow all instructions from the invigilators; violations may lead to disqualification.",
            "Loss of admit card must be reported to the admissions office immediately."
        };

        public AdmitCardDocument(AdmitCardModel model)
        {
            this.model = model;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Black));

                page.Content().Column(column =>
                {
                    column.Item().Element(ComposeHeader);
                    column.Item().PaddingTop(16).Element(ComposeDetailsAndPhoto);
                    column.Item().PaddingTop(18).Element(ComposeEntranceInfo);
                    column.Item().PaddingTop(20).Element(ComposeInstructions);
                    column.Item().PaddingTop(30).Element(ComposeFooter);
                });
            });
        }

        // Single combined university/college logo on the left, organization info beside it,
        // admit-card title on the right - one logo image instead of two separate ones.
        private void ComposeHeader(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Row(inner =>
                    {
                        if (File.Exists(model.UniversityLogoFullPath))
                        {
                            inner.ConstantItem(70).Height(50).Image(model.UniversityLogoFullPath).FitArea();
                        }
                        inner.RelativeItem().PaddingLeft(10).Column(col =>
                        {
                            col.Item().Text(model.OrganizationName ?? string.Empty).FontSize(16).Bold();

                            if (!string.IsNullOrWhiteSpace(model.OrganizationAddress))
                            {
                                col.Item().Text(model.OrganizationAddress).FontSize(9).FontColor(Colors.Grey.Darken1);
                            }

                            string contactLine = string.Join("   ", new[] { model.OrganizationPhone, model.OrganizationEmail }
                                .Where(x => !string.IsNullOrWhiteSpace(x)));
                            if (!string.IsNullOrWhiteSpace(contactLine))
                            {
                                col.Item().Text(contactLine).FontSize(9).FontColor(Colors.Blue.Darken2);
                            }
                        });
                    });

                    row.ConstantItem(160).Column(col =>
                    {
                        col.Item().AlignRight().Text("ADMIT CARD").FontSize(9).FontColor(Colors.Grey.Darken1);
                        col.Item().AlignRight().Text("Entrance Examination").FontSize(13).Bold();
                    });
                });

                column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
            });
        }

        private void ComposeDetailsAndPhoto(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem(2).Column(col =>
                {
                    col.Spacing(8);
                    col.Item().Element(c => DetailRow(c, "Application No", model.ApplicationNo));
                    col.Item().Element(c => DetailRow(c, "Full Name", model.StudentName));
                    col.Item().Element(c => DetailRow(c, "Applied Course", model.CourseName));
                    col.Item().Element(c => DetailRow(c, "Email", model.StudentEmail));
                    col.Item().Element(c => DetailRow(c, "Phone", model.StudentPhone));
                });

                row.ConstantItem(20);

                row.ConstantItem(70).Height(85)
                    .Border(1).BorderColor(Colors.Grey.Lighten2)
                    .Background(Colors.Grey.Lighten5)
                    .AlignCenter().AlignMiddle()
                    .Column(col =>
                    {
                        if (File.Exists(model.StudentPhotoFullPath))
                        {
                            col.Item().Height(83).Image(model.StudentPhotoFullPath).FitArea();
                        }
                        else
                        {
                            col.Item().AlignCenter().Text("STUDENT PHOTO").FontSize(7).FontColor(Colors.Grey.Medium);
                        }
                    });
            });
        }

        private static void DetailRow(IContainer container, string label, string value)
        {
            container.Row(row =>
            {
                row.ConstantItem(130).Text(label).FontSize(9).FontColor(Colors.Grey.Darken1);
                row.ConstantItem(10).Text(":").FontSize(9).FontColor(Colors.Grey.Darken1);
                row.RelativeItem().Text(value ?? string.Empty).FontSize(10).SemiBold().FontColor(Colors.Blue.Darken2);
            });
        }

        private void ComposeEntranceInfo(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Element(c => InfoBox(c, "ENTRANCE DATE", model.AdmitCardDateTime.ToString("yyyy-MM-dd")));
                row.ConstantItem(12);
                row.RelativeItem().Element(c => InfoBox(c, "ENTRANCE TIME", model.AdmitCardDateTime.ToString("hh:mm tt")));
                row.ConstantItem(12);
                row.RelativeItem().Element(c => InfoBox(c, "VENUE", model.Venue));
            });
        }

        private static void InfoBox(IContainer container, string label, string value)
        {
            container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(col =>
            {
                col.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
                col.Item().PaddingTop(2).Text(value ?? string.Empty).FontSize(11).Bold();
            });
        }

        private void ComposeInstructions(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().Text("Instructions").FontSize(12).Bold();
                column.Item().PaddingTop(6).Column(list =>
                {
                    list.Spacing(3);
                    for (int i = 0; i < Instructions.Length; i++)
                    {
                        int number = i + 1;
                        string text = Instructions[i];
                        list.Item().Row(row =>
                        {
                            row.ConstantItem(18).Text($"{number}.").FontSize(9);
                            row.RelativeItem().Text(text).FontSize(9);
                        });
                    }
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignRight().Width(140).Column(col =>
            {
                if (File.Exists(model.SignatureFullPath))
                {
                    col.Item().Height(40).Image(model.SignatureFullPath).FitArea();
                }
                else
                {
                    col.Item().Height(40);
                }
                col.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Grey.Darken1);
                col.Item().AlignCenter().PaddingTop(2).Text("Principal Signature").FontSize(9).FontColor(Colors.Grey.Darken1);
            });
        }
    }
}
