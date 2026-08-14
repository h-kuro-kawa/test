FROM mcr.microsoft.com/dotnet/sdk:8.0

WORKDIR /src
COPY NotepadClone.csproj .
COPY src/ src/

RUN dotnet build NotepadClone.csproj -c Release -o /out

CMD ["true"]
