// Visionneuse PDF : le document s'ouvre dans le navigateur, qui rapporte son nombre de pages (PdfAsync). Relevé au player
// (RELEVES-STUDIO-2 §3) : PageCount 0 avant chargement ; CurrentPage reste 0 page 1 affichée ; CurrentFindText vide ; un
// document qui échoue ou un Document blank garde les sorties précédentes. Un état par contrôle, pas par ligne de galerie.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    readonly Dictionary<string, double> _pdfPages = new(StringComparer.Ordinal);

    // PageCount, CurrentPage, CurrentFindText d'une visionneuse
    FormulaValue? PdfProperty(Element e, string property)
    {
        if (e.Control != "PDFViewer" || property is not ("PageCount" or "CurrentPage" or "CurrentFindText")) return null;
        Track("p:" + e.Name);
        return property switch
        {
            "PageCount" => FormulaValue.New(_pdfPages.GetValueOrDefault(e.Name)),
            "CurrentPage" => FormulaValue.New(0.0),
            _ => FormulaValue.New(""),
        };
    }

    // Nombre de pages rapporté par le navigateur (0 au début d'un chargement)
    public Task<string?> PdfAsync(string target, double pages) =>
        ActAsync(target, false, (e, _) =>
        {
            if (e.Control == "PDFViewer" && _pdfPages.GetValueOrDefault(e.Name) != pages)
            {
                _pdfPages[e.Name] = pages;
                Invalidate("p:" + e.Name);
            }
            return Task.FromResult<FormulaValue>(FormulaValue.New(true));
        });
}
