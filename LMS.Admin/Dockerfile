ARG BASE_IMAGE=shared:Development

FROM ${BASE_IMAGE} AS build
WORKDIR /src
COPY . ./LMS.Admin/
RUN dotnet restore LMS.Admin
RUN dotnet publish LMS.Admin -o out

FROM nginx:latest AS runtime
COPY --from=build /src/LMS.Admin/nginx.conf /etc/nginx/nginx.conf
COPY --from=build /src/out/wwwroot /usr/share/nginx/html
ENTRYPOINT ["nginx", "-g", "daemon off;"]