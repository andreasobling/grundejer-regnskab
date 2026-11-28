FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/AssociationAccounting.Web/AssociationAccounting.Web.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 \
	DisableHttpsRedirection=true
EXPOSE 8080
ENTRYPOINT ["dotnet", "AssociationAccounting.Web.dll"]
