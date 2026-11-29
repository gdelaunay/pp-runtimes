// Visionneuses PDF : le document s'ouvre dans le navigateur, qui rapporte ce qu'il en a lu (PdfAsync). Un état par contrôle,
// pas par ligne de galerie.
// - PDFViewer, relevé au player : PageCount 0 avant chargement ; CurrentPage reste 0 page 1 affichée ;
//   CurrentFindText vide ; un document qui échoue ou un Document blank garde les sorties précédentes.
// - NativePdfViewer : le player web n'ouvre rien (relevé) ; le calque du navigateur (écart assumé) rapporte à sa fermeture
//   PageCount, Status « ok » ou « error », ErrorCode, LastAction « dismissed ». Avant toute ouverture : Status « idle », le
//   reste vide ou 0. Valeurs supposées, d'après la doc des sorties (l'app mobile seule ouvre le document).
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    sealed record PdfState(double Pages, string Status = "idle", string ErrorCode = "", string LastAction = "", double Page = 0, double Zoom = 0);

    readonly Dictionary<string, PdfState> _pdf = new(StringComparer.Ordinal);

    static readonly PdfState PdfIdle = new(0);

    // Sorties d'une visionneuse
    FormulaValue? PdfProperty(Element e, string property)
    {
        var state = _pdf.GetValueOrDefault(e.Name, PdfIdle);
        FormulaValue? value = (e.Control, property) switch
        {
            ("PDFViewer" or "NativePdfViewer", "PageCount") => FormulaValue.New(state.Pages),
            // CurrentPage 0 au chargement (relevé, la barre affichant déjà 1), puis la page rapportée par l'UI
            ("PDFViewer", "CurrentPage") => FormulaValue.New(state.Page),
            ("PDFViewer", "ActualZoom") => FormulaValue.New(state.Zoom),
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
    // `state` : l'UI demande `OnStateChange` (défilement, page imposée, zoom) ; `page` et `zoom` : ce qu'elle rapporte
    public Task<string?> PdfAsync(string target, double pages, string? error = null, double? page = null, double? zoom = null, bool state = false) =>
        ActAsync(target, false, async (e, _) =>
        {
            if (e.Control == "PDFViewer")
            {
                var known = _pdf.GetValueOrDefault(e.Name, PdfIdle);
                var next = known with { Pages = pages, Page = page ?? known.Page, Zoom = zoom ?? known.Zoom };
                if (next != known)
                {
                    _pdf[e.Name] = next;
                    Invalidate("p:" + e.Name);
                }
                return state ? await RunAsync(e, "OnStateChange") : FormulaValue.New(true);
            }
            PdfState? state_ = e.Control switch
            {
                "PDFViewer" => new(pages),
                "NativePdfViewer" => string.IsNullOrEmpty(error) ? new(pages, "ok", "", "dismissed") : new(0, "error", error, "dismissed"),
                _ => null,
            };
            if (state_ != null && _pdf.GetValueOrDefault(e.Name, PdfIdle) != state_)
            {
                _pdf[e.Name] = state_;
                Invalidate("p:" + e.Name);
            }
            return FormulaValue.New(true);
        });
}
