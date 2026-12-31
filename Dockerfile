# Build aşaması (.NET 10 SDK)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Katmanlı restore önbelleği için solution ve proje dosyalarını kopyala
COPY yemeksitesiprojem.sln ./
COPY Entity/Entity.csproj Entity/
COPY DataAccess/DataAccess.csproj DataAccess/
COPY Business/Business.csproj Business/
COPY API/API.csproj API/
COPY Business.Tests/Business.Tests.csproj Business.Tests/

RUN dotnet restore yemeksitesiprojem.sln

# Tüm kaynak dosyaları kopyala ve API projesini Release olarak yayınla
COPY Entity/ Entity/
COPY DataAccess/ DataAccess/
COPY Business/ Business/
COPY API/ API/
COPY Business.Tests/ Business.Tests/

RUN dotnet publish API/API.csproj -c Release -o /app/publish --no-restore

# Çalışma zamanı aşaması (.NET 10 ASP.NET Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

# Program.cs ve UploadsController '../Frontend' yolunu çözdüğü için API -> /app/API, Frontend -> /app/Frontend
WORKDIR /app/API
COPY --from=build /app/publish .
COPY Frontend /app/Frontend
RUN mkdir -p /app/Frontend/assets/uploads

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
EXPOSE 8080

# Render tarafından sağlanan PORT ortam değişkenini (varsayılan 8080) dinle
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet API.dll"]
