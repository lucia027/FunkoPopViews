using CSharpFunctionalExtensions;
using FunkoPop.Shared.Dto.Funko;
using FunkoPop.Shared.Errors;
using FunkoPop.Shared.Services.Common;

namespace FunkoPop.Shared.Services.Funko;

/// <summary>
/// Interfaz que define las operaciones del servicio de Funkos.
/// Hereda las operaciones CRUD y añade la búsqueda por nombre.
/// </summary>
public interface IFunkoService : ICrudService<CreateFunkoDto, UpdateFunkoDto, FunkoDto, long> {
    /// <summary>
    /// Obtiene un Funko mediante su nombre.
    /// </summary>
    /// <param name="name">Nombre del Funko que se desea buscar.</param>
    /// <returns>Resultado con el DTO del Funko encontrado o un error de dominio.</returns>
    Task<Result<FunkoDto, DomainError>> GetByName(string name);

}
