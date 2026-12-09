FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY Dashop.Api.csproj ./
RUN dotnet restore Dashop.Api.csproj

COPY . ./
RUN dotnet publish Dashop.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./
COPY start-dashop.sh ./
RUN sed -i 's/\r$//' start-dashop.sh

EXPOSE 8080
ENTRYPOINT ["sh", "/app/start-dashop.sh"]