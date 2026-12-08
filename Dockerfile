# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SuperShopManagement/SuperShopManagement.csproj SuperShopManagement/
RUN dotnet restore SuperShopManagement/SuperShopManagement.csproj
COPY SuperShopManagement/ SuperShopManagement/
RUN dotnet publish SuperShopManagement/SuperShopManagement.csproj -c Release -o /app/publish --no-restore

# ---- run ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# PDF export (QuestPDF) needs fontconfig and a basic font on Linux
RUN apt-get update && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000
# Render tells the app which port to use through the PORT variable
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000} dotnet SuperShopManagement.dll"]