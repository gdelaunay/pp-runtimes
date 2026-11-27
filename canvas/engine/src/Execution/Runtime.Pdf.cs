// Visionneuses PDF : le document s'ouvre dans le navigateur, qui rapporte ce qu'il en a lu (PdfAsync). Un état par contrôle,
// pas par ligne de galerie.
// - PDFViewer, relevé au player (RELEVES-STUDIO-2 §3) : PageCount 0 avant chargement ; CurrentPage reste 0 page 1 affichée ;
//   CurrentFindText vide ; un document qui échoue ou un Document blank garde les sorties précédentes.
// - NativePdfViewer : le player web n'ouvre rien (§8) ; le calque du navigateur (écart assumé) rapporte à sa fermeture
//   PageCount, Status « ok » ou « error », ErrorCode, LastAction « dismissed ». Avant toute ouverture : Status « idle », le
//   reste vide ou 0. Valeurs supposées, d'après la doc des sorties (l'app mobile seule ouvre le document).
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    sealed record PdfState(double Pages, string Status = "idle", string ErrorCode = "", string LastAction = "");

    readonly Dictionary<string, PdfState> _pdf = new(StringComparer.Ordinal);

    static readonly PdfState PdfIdle = new(0);

    // Sorties d'une visionneuse
    FormulaValue? PdfProperty(Element e, string property)
    {
        var state = _pdf.GetValueOrDefault(e.Name, PdfIdle);
        FormulaValue? value = (e.Control, property) switch
        {
            ("PDFViewer" or "NativePdfViewer", "PageCount") => FormulaValue.New(state.Pages),
            ("PDFViewer", "CurrentPage") => FormulaValue.New(0.0),
            ("PDFViewer", "CurrentFindText") => FormulaValue.New(""),
            ("NativePdfViewer", "Status") => FormulaValue.New(state.Status),
            ("NativePdfViewer", "ErrorCode") => FormulaValue.New(state.ErrorCode),
            ("NativePdfViewer", "LastAction") => FormulaValue.New(state.LastAction),
            _ => null,
        };
        if (value != null) Track("p:" + e.Name);
        return value;
    }

    // Ce que le navigateur a lu : nombre de pages (PDFViewer, à chaque document ouvert) ; pour NativePdfViewer, à la fermeture
    // du calque, avec le code d'échec (vide : ouvert)
    public Task<string?> PdfAsync(string target, double pages, string? error = null) =>
        ActAsync(target, false, (e, _) =>
        {
            PdfState? state = e.Control switch
            {
                "PDFViewer" => new(pages),
                "NativePdfViewer" => string.IsNullOrEmpty(error) ? new(pages, "ok", "", "dismissed") : new(0, "error", error, "dismissed"),
                _ => null,
            };
            if (state != null && _pdf.GetValueOrDefault(e.Name, PdfIdle) != state)
            {
                _pdf[e.Name] = state;
                Invalidate("p:" + e.Name);
            }
            return Task.FromResult<FormulaValue>(FormulaValue.New(true));
        });
}
