# Build konteksti layihənin kök qovluğudur (docker-compose.yml bunu özü verir)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Zapateria.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
# Sayt root olmayan "app" istifadəçisi ilə işləyir; yalnız şəkil qovluğuna yaza bilir
RUN chown -R app:app /app/wwwroot/assets/images
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Zapateria.dll"]
