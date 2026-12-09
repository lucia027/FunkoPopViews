using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using FunkoPop.Shared.Cache;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using NUnit.Framework;
using StackExchange.Redis;

namespace FunkoPop.Tests.Integration.Cache;

[TestFixture]
[Category("Integration")]
[NonParallelizable]
public class RedisPersistenceTests
{
    private IContainer _contenedor = null!;
    private ConnectionMultiplexer _conexion = null!;
    private RedisCache _cache = null!;
    private RedisCacheService _servicio = null!;
    private string _clave = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // Contenedor genérico de la librería ya instalada: no requiere otro paquete NuGet.
        _contenedor = new ContainerBuilder().WithImage("redis:7-alpine")
            .WithPortBinding(6379, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Ready to accept connections"))
            .Build();
        await _contenedor.StartAsync();
        var conexion = $"{_contenedor.Hostname}:{_contenedor.GetMappedPublicPort(6379)}";
        _conexion = await ConnectionMultiplexer.ConnectAsync(conexion);
        _cache = new RedisCache(Options.Create(new RedisCacheOptions { Configuration = conexion }));
    }

    [SetUp]
    public void SetUp()
    {
        _clave = "tests:" + Guid.NewGuid().ToString("N");
        _servicio = new RedisCacheService(_cache, _conexion, Options.Create(new CacheOptions()),
            NullLogger<RedisCacheService>.Instance);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        try
        {
            _cache?.Dispose();
            _conexion?.Dispose();
        }
        finally
        {
            if (_contenedor is not null) await _contenedor.DisposeAsync();
        }
    }

    [Test]
    public async Task GetAsync_ClaveAusente_NoExisteNiDevuelveValor()
    {
        // Arrange
        var clave = _clave;
        // Act
        var resultado = await _servicio.GetAsync<string>(clave);
        // Assert
        resultado.Should().BeNull();
        (await _servicio.ExistsAsync(clave)).Should().BeFalse();
    }

    [Test]
    public async Task SetAsync_Proveedor_ConservaObjectIdYDatosEntreInstancias()
    {
        // Arrange
        var fecha = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var proveedor = new FunkoPop.Shared.Models.Proveedor(ObjectId.Parse("000000000000000000000001"),
            "Proveedor de prueba", false, fecha, fecha);
        var otraInstancia = new RedisCacheService(_cache, _conexion, Options.Create(new CacheOptions()), NullLogger<RedisCacheService>.Instance);
        // Act
        await _servicio.SetAsync(_clave, proveedor);
        // Assert
        (await otraInstancia.GetAsync<FunkoPop.Shared.Models.Proveedor>(_clave)).Should().BeEquivalentTo(proveedor);
        (await otraInstancia.ExistsAsync(_clave)).Should().BeTrue();
    }

    [Test]
    public async Task RemoveAsync_ClaveExistente_EliminaSoloLaClaveIndicada()
    {
        // Arrange
        await _servicio.SetAsync(_clave, "primera");
        await _servicio.SetAsync(_clave + ":otra", "segunda");
        // Act
        await _servicio.RemoveAsync(_clave);
        // Assert
        (await _servicio.GetAsync<string>(_clave)).Should().BeNull();
        (await _servicio.GetAsync<string>(_clave + ":otra")).Should().Be("segunda");
    }

    [Test]
    public async Task GetOrSetAsync_CacheHit_NoEjecutaFactory()
    {
        // Arrange
        await _servicio.SetAsync(_clave, "guardado");
        var llamadas = 0;
        // Act
        var resultado = await _servicio.GetOrSetAsync(_clave, () => { llamadas++; return Task.FromResult<string?>("nuevo"); });
        // Assert
        resultado.Should().Be("guardado");
        llamadas.Should().Be(0);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task GetOrSetAsync_FactoryConYSinValor_GuardaSoloElValorYLiberaElBloqueo(bool conValor)
    {
        // Arrange
        var llamadas = 0;
        string? valor = conValor ? "nuevo" : null;
        // Act
        var resultado = await _servicio.GetOrSetAsync(_clave, () => { llamadas++; return Task.FromResult(valor); });
        // Assert
        resultado.Should().Be(valor);
        llamadas.Should().Be(1);
        (await _servicio.ExistsAsync(_clave)).Should().Be(conValor);
        (await _conexion.GetDatabase().KeyExistsAsync("lock:" + _clave)).Should().BeFalse();
    }

    [Test]
    public async Task GetOrSetAsync_FactoryFalla_LiberaElBloqueoYPermiteReintentar()
    {
        // Arrange
        Func<Task<string?>> factory = () => throw new InvalidOperationException("fallo controlado");
        // Act
        Func<Task> accion = () => _servicio.GetOrSetAsync(_clave, factory);
        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>().WithMessage("fallo controlado");
        (await _conexion.GetDatabase().KeyExistsAsync("lock:" + _clave)).Should().BeFalse();
        (await _servicio.GetOrSetAsync(_clave, () => Task.FromResult<string?>("recuperado"))).Should().Be("recuperado");
    }

    [Test]
    public async Task SetAsync_ExpiracionPersonalizada_ConfiguraTtlRealEnRedis()
    {
        // Arrange
        var expiracion = TimeSpan.FromMinutes(2);
        // Act
        await _servicio.SetAsync(_clave, "valor", expiracion);
        // Assert
        var ttl = await _conexion.GetDatabase().KeyTimeToLiveAsync(_clave);
        ttl.Should().NotBeNull();
        ttl!.Value.Should().BeGreaterThan(TimeSpan.Zero).And.BeLessThanOrEqualTo(expiracion);
    }
}
