# La imagen se arma en dos etapas. La primera trae el SDK entero para compilar; la segunda,
# solo lo necesario para correr. Lo que queda en la imagen final es la segunda: el SDK pesa
# más de un giga y para correr la aplicación no hace falta.

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS construir
WORKDIR /obra

# El .csproj primero y solo el .csproj: bajar los paquetes es el paso lento, y así esa capa
# se rehace únicamente cuando cambian las dependencias. Tocar una vista no vuelve a bajarlos.
COPY RecetarioMVC.csproj ./
RUN dotnet restore RecetarioMVC.csproj

COPY . ./
RUN dotnet publish RecetarioMVC.csproj -c Release -o /publicado --no-restore


# aspnet y no runtime, que no trae ASP.NET Core. Esta es la de Debian, que incluye ICU: la
# aplicación usa la cultura es-AR para los decimales con coma, y sin ICU esa cultura no existe.
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app

# QuestPDF dibuja los PDF con Skia, que en Linux necesita fontconfig para buscar las
# tipografías. La imagen base no lo trae, y sin él los PDF fallan recién al generarse.
# Tampoco trae ninguna tipografía: fonts-liberation es la que usan los PDF fuera de Windows.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 fonts-liberation \
    && rm -rf /var/lib/apt/lists/*

COPY --from=construir /publicado ./

# Sin root: si alguien vulnerara la aplicación, no tendría control del contenedor
USER app

# Desde .NET 8 las imágenes escuchan en el 8080 y no en el 80
EXPOSE 8080
ENTRYPOINT ["dotnet", "RecetarioMVC.dll"]
