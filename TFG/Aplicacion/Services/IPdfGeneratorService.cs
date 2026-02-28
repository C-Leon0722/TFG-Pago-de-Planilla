using QuestPDF.Infrastructure;

namespace Aplicacion.Services
{
    public interface IPdfGeneratorService
    {
        byte[] GeneratePdf(Action<IDocumentContainer> compose);
    }
}
