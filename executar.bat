@echo off
echo ====================================================================
echo BioGaze Wrapper - Avaliacao de Qualidade de Imagens
echo ====================================================================
echo.

REM Navega para a pasta do CSharpApp
cd /d "%~dp0CSharpApp"

REM Verifica se appsettings.json existe
if not exist "appsettings.json" (
    echo [ERRO] Arquivo appsettings.json nao encontrado!
    echo [INFO] Execute primeiro: configurar.bat
    echo.
    pause
    exit /b 1
)

echo [Preparacao]
echo.

REM Restaura pacotes NuGet (se necessário)
echo [1/3] Restaurando pacotes NuGet...
dotnet restore > nul 2>&1
if errorlevel 1 (
    echo [AVISO] Falha ao restaurar pacotes. Tentando continuar...
) else (
    echo [OK] Pacotes restaurados.
)

echo.

REM Compila o projeto
echo [2/3] Compilando projeto...
dotnet build -c Release --no-restore > nul 2>&1
if errorlevel 1 (
    echo [ERRO] Falha na compilacao!
    echo.
    echo Execute manualmente:
    echo   cd CSharpApp
    echo   dotnet build
    echo.
    pause
    exit /b 1
)
echo [OK] Projeto compilado com sucesso.
echo.

REM Executa o programa
echo [3/3] Executando avaliacao...
echo.
echo ====================================================================
echo.

dotnet run -c Release --no-build

echo.
echo ====================================================================
echo Execucao finalizada!
echo ====================================================================
echo.

REM Abre o CSV gerado (se existir)
if exist "resultados_biogaze.csv" (
    echo [INFO] Arquivo CSV gerado: resultados_biogaze.csv
    echo.
    choice /C SN /M "Deseja abrir o CSV no Excel/LibreOffice"
    if errorlevel 2 goto fim
    if errorlevel 1 start "" "resultados_biogaze.csv"
)

:fim
pause
