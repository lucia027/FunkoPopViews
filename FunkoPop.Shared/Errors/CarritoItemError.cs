namespace FunkoPop.Shared.Errors;

/// <summary>
/// Clase que proporciona los errores relacionados con las operaciones de CarritoItem.
/// </summary>
public static class CarritoItemError
{
/// <summary>
/// Genera un error de conflicto cuando ya existe un Funko con el mismo nombre.
/// </summary>
/// <param name="name">Nombre del Funko que ya está registrado.</param>
/// <returns>Error de tipo ConflictError.</returns>
public static ConflictError StockInsuficente(string name) {
    return new ConflictError($"No se pueden añadir más unidades de '{name}'");
}
}