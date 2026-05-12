ARG BASE_IMAGE=shared:Development

FROM ${BASE_IMAGE} AS build
WORKDIR /src
COPY . ./LMS.API/
RUN dotnet restore LMS.API
RUN dotnet publish LMS.API -o out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ENV ASPNETCORE_ENVIRONMENT=Development
WORKDIR /App
COPY --from=build /src/out .
ENTRYPOINT ["dotnet", "LMS.API.dll"]