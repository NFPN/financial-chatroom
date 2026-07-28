FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/FinancialChatRoom.Api/FinancialChatRoom.Api.csproj", "src/FinancialChatRoom.Api/"]
COPY ["src/FinancialChatRoom.Application/FinancialChatRoom.Application.csproj", "src/FinancialChatRoom.Application/"]
COPY ["src/FinancialChatRoom.Domain/FinancialChatRoom.Domain.csproj", "src/FinancialChatRoom.Domain/"]
COPY ["src/FinancialChatRoom.Infrastructure/FinancialChatRoom.Infrastructure.csproj", "src/FinancialChatRoom.Infrastructure/"]
RUN dotnet restore "src/FinancialChatRoom.Api/FinancialChatRoom.Api.csproj"
COPY . .
WORKDIR "/src/src/FinancialChatRoom.Api"
RUN dotnet publish "FinancialChatRoom.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FinancialChatRoom.Api.dll"]
