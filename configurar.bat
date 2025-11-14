@echo off
echo ====================================================================
echo BioGaze Wrapper - Assistente de Configuracao
echo ====================================================================
echo.

REM Verifica se appsettings.json existe
if not exist "CSharpApp\appsettings.json" (
    echo [AVISO] appsettings.json nao encontrado!
    echo [INFO] Copiando template...
    copy "CSharpApp\appsettings.template.json" "CSharpApp\appsettings.json" > nul
    if errorlevel 1 (
        echo [ERRO] Falha ao copiar template!
        pause
        exit /b 1
    )
    echo [OK] Template copiado para appsettings.json
    echo.
)

echo [Etapa 1/3] Detectando Python DLL...
echo.

REM Tenta detectar a DLL do Python
python -c "import sys; print(sys.base_prefix + '\\python' + str(sys.version_info.major) + str(sys.version_info.minor) + '.dll')" > temp_dll_path.txt 2>nul

if errorlevel 1 (
    echo [AVISO] Nao foi possivel detectar automaticamente a DLL do Python.
    echo [INFO] Edite manualmente CSharpApp\appsettings.json
    echo.
    goto step2
)

set /p PYTHON_DLL=<temp_dll_path.txt
del temp_dll_path.txt

echo [OK] Python DLL detectada: %PYTHON_DLL%
echo.

REM Verifica se a DLL existe
if not exist "%PYTHON_DLL%" (
    echo [AVISO] DLL nao encontrada no caminho detectado!
    echo [INFO] Edite manualmente CSharpApp\appsettings.json
    echo.
    goto step2
)

echo [INFO] Atualizando appsettings.json com caminho da DLL...
REM Aqui poderia usar PowerShell para atualizar o JSON, mas por simplicidade vamos apenas informar
echo [INFO] CONFIGURE MANUALMENTE a Python DLL em CSharpApp\appsettings.json
echo.
echo   Caminho detectado: %PYTHON_DLL%
echo.

:step2
echo [Etapa 2/3] Verificando ambiente virtual...
echo.

if exist "..\.venv\" (
    echo [OK] Ambiente virtual encontrado: ..\.venv\
    echo.
) else (
    echo [AVISO] Ambiente virtual nao encontrado!
    echo [INFO] Certifique-se de que o BioGaze tem um ambiente virtual em .venv
    echo.
)

echo [Etapa 3/3] Verificando dependencias C#...
echo.

where dotnet > nul 2>&1
if errorlevel 1 (
    echo [ERRO] .NET nao encontrado!
    echo [INFO] Instale o .NET SDK 8.0 ou superior
    echo [INFO] Download: https://dotnet.microsoft.com/download
    echo.
    pause
    exit /b 1
)

dotnet --version
echo [OK] .NET encontrado!
echo.

echo ====================================================================
echo Configuracao concluida!
echo ====================================================================
echo.
echo PROXIMOS PASSOS:
echo.
echo 1. Edite CSharpApp\appsettings.json e configure:
echo    - PythonDLL: caminho completo para pythonXX.dll
echo    - PastaImagens: caminho para a pasta com imagens
echo.
echo 2. Execute: executar.bat
echo.
echo ====================================================================
echo.
pause
