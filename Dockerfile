# ---- build stage: dotnet SDK(約800MB)でビルドするだけの使い捨てステージ ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src
COPY NotepadClone.csproj .
COPY src/ src/
COPY tests/ tests/

RUN dotnet build NotepadClone.csproj -c Release -o /out

# ---- test stage: WinFormsに依存しないNotepadCoreのロジックを、このLinuxコンテナ上で
#      実際にユニットテスト実行して検証する(net8.0でビルドされるためLinux上でも実行できる)。
#      exportがこのステージに依存しているため、テストが1件でも失敗するとイメージ全体のビルドが失敗する。
FROM build AS test
RUN dotnet test tests/NotepadCore.Tests/NotepadCore.Tests.csproj -c Release

# ---- export stage: 成果物のNotepad.exeだけを持つ最小イメージ ----
# FROM scratch は「何も入っていない空のイメージ」。SDKもOSも含まれないため
# 実行はできないが、ファイルを保管・取り出すだけなら十分。
FROM scratch AS export
COPY --from=test /out/Notepad.exe /Notepad.exe
