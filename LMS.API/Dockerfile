ARG BASE_IMAGE=shared:Development

FROM ${BASE_IMAGE} AS build
WORKDIR /src
COPY . ./LMS.API/
RUN dotnet restore LMS.API
RUN dotnet publish LMS.API -o out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ENV ASPNETCORE_ENVIRONMENT=Production
WORKDIR /App
COPY --from=build /src/out .
RUN mkdir -p /App/App_Data/private /App/wwwroot/uploads \
 && chown -R $APP_UID:$APP_UID /App/App_Data /App/wwwroot
USER $APP_UID
ENTRYPOINT ["dotnet", "LMS.API.dll"]