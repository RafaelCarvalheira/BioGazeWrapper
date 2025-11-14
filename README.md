# BioGaze Wrapper

**Subprojeto autocontido** para integração Python.NET do BioGaze com aplicações C#.

Esta pasta pode ser movida para qualquer localização e continuará funcionando, desde que mantida como subpasta do projeto BioGaze principal.

---

## 📁 Estrutura

```
BioGazeWrapper/                    (esta pasta - relocável)
├── README.md                       (este arquivo)
├── configurar.bat                  (assistente de configuração)
├── executar.bat                    (executa a aplicação)
│
├── wrapper/                        (Wrapper Python)
│   ├── __init__.py
│   └── biogaze_wrapper.py
│
└── CSharpApp/                      (Aplicação C# Console)
    ├── Program.cs
    ├── Services/
    │   └── PythonAvaliacaoService.cs
    ├── Models/
    │   └── ResultadoAvaliacao.cs
    ├── appsettings.json            (configuração - paths relativos)
    ├── appsettings.template.json   (template de configuração)
    └── AvaliacaoQualidade.ConsoleApp.csproj
```

---

## 🚀 Quick Start (3 passos)

### 1️⃣ Configure

```bash
configurar.bat
```

Isso irá:
- Detectar automaticamente a Python DLL
- Verificar ambiente virtual
- Verificar dependências .NET

### 2️⃣ Edite `CSharpApp/appsettings.json`

Abra `CSharpApp\appsettings.json` e configure:

```json
{
  "Python": {
    "PythonDLL": "SEU_CAMINHO_AQUI\\python311.dll",
    "ScriptPath": "../..",
    "ModuleName": "BioGazeWrapper.wrapper.biogaze_wrapper",
    "VirtualEnvPath": "../../.venv"
  },
  "Avaliacao": {
    "PastaImagens": "CAMINHO_PARA_SUAS_IMAGENS",
    "ArquivoSaidaCSV": "./resultados_biogaze.csv"
  }
}
```

**⚠️ IMPORTANTE:**
- `PythonDLL`: Caminho **ABSOLUTO** para `pythonXX.dll`
- `ScriptPath`: Caminho **RELATIVO** para a raiz do BioGaze (geralmente `../..`)
- `VirtualEnvPath`: Caminho **RELATIVO** para `.venv` (geralmente `../../.venv`)
- `PastaImagens`: Pode ser **ABSOLUTO** ou **RELATIVO**

### 3️⃣ Execute

```bash
executar.bat
```

---

## 📝 Paths Relativos vs Absolutos

### ✅ Paths Relativos (recomendado para portabilidade)

Relativos ao diretório do executável (`CSharpApp/bin/Release/net8.0/`):

```json
"ScriptPath": "../..",              // Aponta para BioGaze (raiz)
"VirtualEnvPath": "../../.venv",    // Aponta para BioGaze/.venv
"ArquivoSaidaCSV": "./resultados.csv"  // Cria no diretório do executável
```

### ✅ Paths Absolutos

```json
"PythonDLL": "C:\\Python311\\python311.dll",
"PastaImagens": "C:\\MinhasPastas\\Imagens"
```

---

## 🔧 Como Funciona

### Hierarquia de Pastas

```
BioGaze/                           (raiz do projeto)
├── .venv/                          (ambiente virtual Python)
├── detectors/                      (código BioGaze)
├── landmarks/
├── ...
│
└── BioGazeWrapper/                 (ESTA PASTA - relocável)
    ├── wrapper/
    │   └── biogaze_wrapper.py      → importa de ../detectors, ../landmarks, etc.
    │
    └── CSharpApp/
        └── bin/Release/net8.0/
            └── app.exe             → executa daqui (3 níveis abaixo de BioGaze)
```

### Resolução de Paths

O executável C# está em: `BioGazeWrapper/CSharpApp/bin/Release/net8.0/`

Logo:
- `../..` = `BioGazeWrapper/CSharpApp/`
- `../../..` = `BioGazeWrapper/`
- `../../../..` = `BioGaze/` ← **raiz do projeto**

---

## 📋 Requisitos

### Python
- Python 3.9+ instalado
- Ambiente virtual do BioGaze configurado em `../../.venv`
- Dependências do BioGaze instaladas no ambiente virtual

### C#
- .NET 8.0 SDK ou superior
- Pacotes NuGet (instalados automaticamente):
  - pythonnet 3.0.3
  - CsvHelper 30.0.1
  - Microsoft.Extensions.Configuration

---

## 🎯 Uso

### Executar

```bash
executar.bat
```

### Executar Manualmente

```bash
cd CSharpApp
dotnet restore
dotnet build -c Release
dotnet run -c Release
```

---

## 📊 Saída

### Console
```
╔═══════════════════════════════════════════════════════════╗
║   BioGaze - Avaliação de Qualidade de Imagens (C#)      ║
╚═══════════════════════════════════════════════════════════╝

[1/10] Processando foto1.jpg... [OK]
[2/10] Processando foto2.jpg... [REJEITADA]
...

  Total de Imagens:      10
  Imagens Aprovadas:     7
  Imagens Rejeitadas:    3
  Taxa de Aprovação:     70.0%
```

### CSV (`resultados_biogaze.csv`)

Gerado no diretório do executável com 14 colunas de features + status:

```csv
NomeArquivo,head_without_covering,eyes_open,...,Aprovada,MotivoRejeicao
foto1.jpg,1,1,1,...,True,
foto2.jpg,1,0,1,...,False,"eyes_open"
```

---

## 🔍 Features Avaliadas (14 total)

1. ✓ Head without covering
2. ✓ Eyes open
3. ✓ No sunglasses
4. ✓ No posterization
5. ✓ Gaze in camera
6. ✓ Neutral expression
7. ✓ In focus
8. ✓ Correct exposure
9. ✓ No makeup
10. ✓ No pixelation
11. ✓ Frontal pose
12. ✓ Correct saturation
13. ✓ Uniform background
14. ✓ Uniform face lighting

---

## 📦 Relocação da Pasta

Para mover `BioGazeWrapper` para outro local:

### Opção 1: Mover dentro do BioGaze (recomendado)
```
BioGaze/
├── src/
└── BioGazeWrapper/    ← pode mover para aqui
```

**Ajustar em `appsettings.json`:**
```json
"ScriptPath": "../../..",       // Agora precisa subir 3 níveis
"VirtualEnvPath": "../../../.venv"
```

### Opção 2: Mover para fora do BioGaze
```
MeuProjeto/
├── BioGaze/
└── BioGazeWrapper/    ← movido para cá
```

**Ajustar em `appsettings.json`:**
```json
"ScriptPath": "../../BioGaze",
"VirtualEnvPath": "../../BioGaze/.venv"
```

---

## ⚙️ Configuração Avançada

### Usar Python Global (sem venv)

Remova `VirtualEnvPath` do `appsettings.json`:

```json
{
  "Python": {
    "PythonDLL": "C:\\Python311\\python311.dll",
    "ScriptPath": "../..",
    "ModuleName": "BioGazeWrapper.wrapper.biogaze_wrapper"
    // VirtualEnvPath removido
  }
}
```

⚠️ Certifique-se de que as dependências do BioGaze estão instaladas globalmente.

### Processar Apenas Algumas Imagens

Crie uma pasta separada com as imagens:

```json
"PastaImagens": "./MinhasImagensTeste"
```

### Múltiplos appsettings

Crie cópias:
- `appsettings.desenvolvimento.json`
- `appsettings.producao.json`

Renomeie para `appsettings.json` antes de executar.

---

## 🐛 Troubleshooting

| Erro | Solução |
|------|---------|
| "Python DLL não encontrada" | Verifique caminho absoluto em `PythonDLL` |
| "Módulo não encontrado" | Verifique `ScriptPath` aponta para raiz do BioGaze |
| "No module named 'cv2'" | Verifique `VirtualEnvPath` aponta para `.venv` correto |
| "Pasta de imagens não encontrada" | Use caminho absoluto ou relativo correto |

### Debug de Paths

O programa exibe os paths resolvidos ao iniciar:

```
[Configuração]
  Python DLL: C:\...\python311.dll
  Script Path: C:\...\BioGaze
  Ambiente Virtual: C:\...\BioGaze\.venv
  Pasta Imagens: C:\...\Imagens
```

Verifique se estão corretos!

---

## 📚 Documentação Completa

- [CSharpApp/README.md](CSharpApp/README.md) - Detalhes do app C#
- [wrapper/biogaze_wrapper.py](wrapper/biogaze_wrapper.py) - Código do wrapper Python

---

## 💡 Exemplos de Uso

### Processar Pasta de Imagens

```bash
# 1. Configure a pasta em appsettings.json
# 2. Execute
executar.bat
```

### Integrar com Seu Código C#

```csharp
using AvaliacaoQualidade.ConsoleApp.Services;

var servico = new PythonAvaliacaoService(
    pythonDll: "C:\\Python311\\python311.dll",
    scriptPath: "C:\\BioGaze",
    moduleName: "BioGazeWrapper.wrapper.biogaze_wrapper",
    virtualEnvPath: "C:\\BioGaze\\.venv"
);

var resultado = servico.AvaliarImagem("foto.jpg");
Console.WriteLine($"Aprovada: {resultado.Aprovada}");
```

---

## ⚖️ Licença

Este wrapper integra com o projeto BioGaze. Consulte a licença do BioGaze principal.

---

**Desenvolvido com ❤️ usando Python.NET**
