// Connecteur de l'app (source ServiceInfo du .msapr), d'après la description WADL que Studio y enregistre (Loading/Wadl).
namespace PpCanvas.Model;

// Name : nom dans les formules (espace de noms des opérations). Api : nom de l'API (shared_office365users). Types : types
// nommés des paramètres et des réponses
sealed record Connector(string Name, string Api, IReadOnlyList<Operation> Operations, IReadOnlyDictionary<string, WadlType> Types);

// Opération, appelée par Connecteur.Name(…) : obligatoires en arguments dans l'ordre de Params, puis les optionnels dans un
// dernier argument record. Path : chemin relatif à l'adresse de l'API dans l'environnement, paramètres entre accolades
// ({connectionId} : connexion utilisée). Response : null si l'opération ne renvoie rien. Behavior : écriture (méthode
// autre que GET), réservée aux formules d'action
sealed record Operation(string Name, string Method, string Path, IReadOnlyList<OperationParam> Params, WadlType? Response)
{
    public bool Behavior => Method != "GET";
}

enum ParamLocation { Path, Query, Header, Body, Binary }

// Paramètre d'une opération ; Body : champ du corps JSON ; Binary : le corps entier, en octets (photo…), passé en data URI
sealed record OperationParam(string Name, ParamLocation In, WadlType Type, bool Required, string? Default);

// Types JSON de la WADL : scalaire (string, number, integer, boolean, dateTimeString, dateString, untypedObject, image ;
// blob : corps binaire),
// tableau, objet, type nommé (Connector.Types)
abstract record WadlType;
sealed record WadlScalar(string Kind) : WadlType;
sealed record WadlArray(WadlType Items) : WadlType;
sealed record WadlObject(IReadOnlyList<(string Name, WadlType Type)> Properties) : WadlType;
sealed record WadlRef(string Name) : WadlType;
