FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/FinancialChatRoom.Bot/FinancialChatRoom.Bot.csproj", "src/FinancialChatRoom.Bot/"]
RUN dotnet restore "src/FinancialChatRoom.Bot/FinancialChatRoom.Bot.csproj"
COPY . .
WORKDIR "/src/src/FinancialChatRoom.Bot"
RUN dotnet publish "FinancialChatRoom.Bot.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FinancialChatRoom.Bot.dll"]
