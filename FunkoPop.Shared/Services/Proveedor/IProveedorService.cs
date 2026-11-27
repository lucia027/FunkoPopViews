using FunkoPop.Shared.Dto.Proveedor;
using FunkoPop.Shared.Dtos.Proveedor;
using FunkoPop.Shared.Services.Common;

namespace FunkoPop.Shared.Services.Proveedor;

/// <summary>
/// Interfaz que define las operaciones del servicio de proveedores.
/// Hereda las operaciones CRUD para trabajar con los DTOs y los identificadores de proveedores.
/// </summary>
public interface IProveedorService : ICrudService<CreateProveedorDto, UpdateProveedorDto, ProveedorDto, string> {
}
