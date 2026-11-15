// Erreur renvoyée au client comme Dataverse : statut HTTP, { "error": { "code", "message" } } ; messages repris de Dataverse
namespace Dataworld.Api;

sealed class ODataException(int status, string code, string message) : Exception(message)
{
    public int Status => status;
    public string Code => code;

    public static ODataException BadRequest(string message) => new(400, "0x80060888", message);

    public static ODataException NotFound(string entity, Guid id) => new(404, "0x80040217", $"{entity} With Id = {id} Does Not Exist");

    public static ODataException Validation(string message) => new(400, "0x80044331", $"A validation error occurred. {message}");
}
