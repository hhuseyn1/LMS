FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ./LMS.Domain/        ./LMS.Domain/
COPY ./LMS.Infrastructure ./LMS.Infrastructure/
COPY ./LMS.Application/   ./LMS.Application/
COPY ./LMS.Client/        ./LMS.Client/