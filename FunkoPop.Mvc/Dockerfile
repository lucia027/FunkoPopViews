# Compilación: MVC publica también su referencia a Shared y SeedImages.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FunkoPop.Shared/FunkoPop.Shared.csproj FunkoPop.Shared/
COPY FunkoPop.Mvc/FunkoPop.Mvc.csproj FunkoPop.Mvc/
RUN dotnet restore FunkoPop.Mvc/FunkoPop.Mvc.csproj

COPY FunkoPop.Shared/ FunkoPop.Shared/
COPY FunkoPop.Mvc/ FunkoPop.Mvc/
RUN dotnet publish FunkoPop.Mvc/FunkoPop.Mvc.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Ejecución: sin SDK ni código fuente.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Un volumen nuevo hereda esta carpeta, escribible por el usuario de la aplicación.
RUN mkdir -p /app/wwwroot/uploads && chown -R app:app /app/wwwroot/uploads
USER app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "FunkoPop.Mvc.dll"]
