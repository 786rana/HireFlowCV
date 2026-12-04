using HireFlow.Api.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HireFlow.Api.Services;

public static class ResumePdfGenerator
{
    public static byte[] Generate(ResumeDto resume) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(t => t.FontSize(10.5f));

            page.Content().Column(column =>
            {
                column.Spacing(8);
                column.Item().Text(resume.FullName).FontSize(22).Bold();
                var contact = string.Join(" · ", new[] { resume.Email, resume.Phone, resume.City }.Where(s => !string.IsNullOrWhiteSpace(s)));
                column.Item().Text(contact).FontColor(Colors.Grey.Darken2);

                if (!string.IsNullOrWhiteSpace(resume.Summary))
                    Section(column, "Summary", s => s.Item().Text(resume.Summary));

                if (resume.Experiences.Count > 0)
                    Section(column, "Experience", s =>
                    {
                        foreach (var x in resume.Experiences)
                            s.Item().Column(entry =>
                            {
                                entry.Item().Text(t =>
                                {
                                    t.Span(x.Role).Bold();
                                    t.Span($", {x.Company}  ({x.StartDate} – {x.EndDate})");
                                });
                                if (!string.IsNullOrWhiteSpace(x.Description)) entry.Item().Text(x.Description);
                            });
                    });

                if (resume.Educations.Count > 0)
                    Section(column, "Education", s =>
                    {
                        foreach (var x in resume.Educations)
                            s.Item().Text(t =>
                            {
                                t.Span(x.Degree).Bold();
                                t.Span($", {x.Institution}  ({x.StartYear} – {x.EndYear})");
                            });
                    });

                if (resume.Skills.Count > 0)
                    Section(column, "Skills", s => s.Item().Text(string.Join(", ", resume.Skills)));
            });
        })).GeneratePdf();

    private static void Section(ColumnDescriptor column, string title, Action<ColumnDescriptor> body)
    {
        column.Item().PaddingTop(6).Column(section =>
        {
            section.Spacing(4);
            section.Item().Text(title).FontSize(13).Bold();
            section.Item().LineHorizontal(0.75f).LineColor(Colors.Grey.Medium);
            body(section);
        });
    }
}
