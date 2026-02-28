using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Aplicacion.Services
{
    public class PdfGeneratorService : IPdfGeneratorService
    {
        public byte[] GeneratePdf(Action<IDocumentContainer> compose)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                compose(container);
            });

            return document.GeneratePdf();
        }
    }
}
