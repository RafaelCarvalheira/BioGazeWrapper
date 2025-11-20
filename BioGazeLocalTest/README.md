# BioGaze Local Test

Aplicação de teste local para avaliação de qualidade de imagens faciais usando BioGaze.

## 📋 Descrição

Este projeto permite testar o BioGaze localmente **sem conectar ao banco de dados Oracle**, ideal para:

- ✅ Validar a configuração antes de ir para produção
- ✅ Testar o BioGaze com fotos de exemplo
- ✅ Verificar se a integração Python.NET está funcionando
- ✅ Visualizar resultados em formato CSV e HTML
- ✅ Validar manualmente os resultados da avaliação

## 🏗️ Arquitetura do Projeto

```
BioGazeLocalTest/
├── Program.cs                      # Ponto de entrada (orquestração)
├── appsettings.json                # Configurações
├── Models/
│   ├── FotoInput.cs                # Modelo de foto de entrada
│   └── ResultadoAvaliacao.cs       # Modelo de resultado
├── Services/
│   ├── FileService.cs              # Busca e organiza arquivos
│   ├── CsvService.cs               # Gera CSV e resumo estatístico
│   ├── RelatorioHtmlService.cs     # Gera relatório HTML interativo
│   └── PythonAvaliacaoService.cs   # Integração com Python (BioGaze)
└── README.md                       # Este arquivo
```

## 🚀 Como Usar

### Pré-requisitos

1. **.NET 8.0 SDK** instalado
2. **Python 3.9+** instalado
3. **Ambiente virtual Python** configurado (`.venv/` na raiz do BioGazeWrapper)
4. **BioGaze** configurado e funcionando

### Passo 1: Preparar Fotos de Teste

Crie uma pasta com fotos para testar:

```
C:\BioGaze_Testes\
├── input\
│   └── fotos_teste\
│       ├── foto001.jpg
│       ├── foto002.jpg
│       └── foto003.jpg
└── output\  (será criada automaticamente)
```

### Passo 2: Configurar `appsettings.json`

Edite o arquivo `appsettings.json` e ajuste:

1. **`Input:PastaFotos`**: Caminho da pasta com as fotos
2. **`Output:PastaBase`**: Onde salvar os resultados
3. **`Python:PythonDLL`**: Caminho da DLL do Python

**Como encontrar o caminho da DLL do Python:**

```bash
python -c "import sys; print(sys.base_prefix + '\\python' + sys.version.split()[0].replace('.', '')[:2] + '.dll')"
```

Exemplo de configuração:

```json
{
  "Input": {
    "PastaFotos": "C:\\BioGaze_Testes\\input\\fotos_teste",
    "BuscaRecursiva": false
  },
  "Output": {
    "PastaBase": "C:\\BioGaze_Testes\\output",
    "OrganizarFotosPorResultado": true,
    "AbrirHtmlAutomaticamente": true
  },
  "Python": {
    "PythonDLL": "C:\\Python311\\python311.dll",
    "ScriptPath": "../../..",
    "ModuleName": "wrapper.biogaze_wrapper",
    "VirtualEnvPath": "../../../.venv"
  }
}
```

### Passo 3: Compilar e Executar

No terminal, dentro da pasta `BioGazeLocalTest/`:

```bash
# Restaurar dependências
dotnet restore

# Compilar
dotnet build

# Executar
dotnet run
```

Ou compile em Release para melhor performance:

```bash
dotnet run --configuration Release
```

## 📊 O Que Será Gerado

Após a execução, você terá em `C:\BioGaze_Testes\output\`:

### 1. **`resultados.csv`**

CSV com resultados detalhados:

| PID | NomeArquivo | head_without_covering | eyes_open | ... | Aprovada | MotivoRejeicao |
|-----|-------------|----------------------|-----------|-----|----------|----------------|
| 1   | foto001.jpg | 1                    | 1         | ... | True     |                |
| 2   | foto002.jpg | 1                    | 0         | ... | False    | eyes_open      |

### 2. **`relatorio.html`**

Relatório HTML interativo que mostra:
- 📈 Estatísticas gerais (aprovadas, rejeitadas, tempo médio)
- 🖼️ Cada foto lado a lado com seus resultados
- 🎨 Cores: verde (aprovada), vermelho (rejeitada)
- 🔍 Features coloridas: verde (passou), vermelho (falhou), laranja (não avaliado)
- 🔘 Filtros: Mostrar todas / Apenas aprovadas / Apenas rejeitadas

**Abre automaticamente no navegador ao final!**

### 3. **`resumo_estatistico.txt`**

Resumo em texto com:
- Total de fotos avaliadas
- Taxa de aprovação/rejeição
- Tempo de processamento
- Features que mais falharam

### 4. **Fotos organizadas** (se habilitado)

```
output\
├── aprovadas\
│   ├── foto001.jpg
│   └── foto005.jpg
└── rejeitadas\
    ├── eyes_open\
    │   └── foto002.jpg
    ├── in_focus\
    │   └── foto003.jpg
    └── nao_avaliadas\
        └── foto004.jpg
```

## 🔍 Entendendo o Código

### 1. **`Program.cs`** - Orquestração Principal

```csharp
// FLUXO:
1. Carrega configurações (appsettings.json)
2. Busca fotos na pasta de entrada
3. Inicializa Python e BioGaze (carrega modelos ML)
4. Processa cada foto:
   - Chama Python
   - Recebe 14 features
   - Calcula tempo de processamento
5. Gera CSV com resultados
6. Gera relatório HTML
7. (Opcional) Organiza fotos em pastas
8. Abre HTML no navegador
```

### 2. **`FileService.cs`** - Gerenciamento de Arquivos

```csharp
// RESPONSABILIDADES:
- Buscar fotos em uma pasta (*.jpg, *.jpeg, *.png, *.bmp)
- Validar se são imagens válidas
- Organizar fotos por resultado (aprovadas/rejeitadas)
- Copiar arquivos
```

### 3. **`PythonAvaliacaoService.cs`** - Integração Python

```csharp
// RESPONSABILIDADES:
- Inicializar runtime Python (Python.NET)
- Carregar módulo wrapper.biogaze_wrapper
- Chamar funções Python:
  • inicializar() → carrega modelos ML
  • avaliar_imagem(caminho) → retorna dict com 14 features
  • obter_features() → retorna lista de nomes
- Converter dados Python ↔ C#:
  • dict Python → Dictionary<string, int> C#
  • list Python → List<string> C#
```

### 4. **`CsvService.cs`** - Geração de CSV

```csharp
// RESPONSABILIDADES:
- Gerar CSV com todas as colunas (PID, features, aprovada, motivo)
- Gerar resumo estatístico em TXT
- Usa biblioteca CsvHelper para facilitar
```

### 5. **`RelatorioHtmlService.cs`** - Relatório HTML

```csharp
// RESPONSABILIDADES:
- Gera HTML completo com CSS e JavaScript embutidos
- Cards visuais para cada foto
- Estatísticas no topo
- Filtros interativos
- Usa file:/// para carregar imagens locais
```

### 6. **`ResultadoAvaliacao.cs`** - Modelo de Dados

```csharp
// PROPRIEDADES:
- PID, NomeArquivo, CaminhoArquivo
- Features (Dictionary<string, int>)
- Aprovada (propriedade calculada)
- MotivoRejeicao (features que falharam)
- TotalFeaturesAvaliadas, TotalFeaturesAprovadas

// MÉTODOS:
- ObterValorFeature(nome)
- DefinirValorFeature(nome, valor)
- ToString() / ToStringDetalhado()
```

## 🛠️ Solução de Problemas

### Erro: "Python DLL não encontrada"

**Causa:** Caminho da DLL do Python está incorreto.

**Solução:**
```bash
# Execute para encontrar o caminho correto:
python -c "import sys; print(sys.base_prefix + '\\python' + sys.version.split()[0].replace('.', '')[:2] + '.dll')"

# Atualize em appsettings.json
```

### Erro: "Módulo Python não foi carregado"

**Causa:** Caminho do `ScriptPath` ou `VirtualEnvPath` está incorreto.

**Solução:**
- Verifique se `wrapper/biogaze_wrapper.py` existe
- Ajuste `ScriptPath` para apontar para a raiz do BioGazeWrapper
- Verifique se `.venv/` existe e está configurado

### Erro: "Nenhuma foto encontrada"

**Causa:** Pasta de entrada não existe ou está vazia.

**Solução:**
- Verifique o caminho em `Input:PastaFotos`
- Coloque arquivos .jpg, .jpeg, .png ou .bmp na pasta

### Modelos demoram muito para carregar

**Normal!** Na primeira execução, os modelos de deep learning demoram 1-2 minutos para carregar na memória. Nas avaliações subsequentes (mesmo processo), eles ficam em cache.

## 📝 Próximos Passos

Depois de testar localmente e validar os resultados:

1. ✅ Verifique se as avaliações fazem sentido
2. ✅ Compare manualmente algumas fotos com os resultados
3. ✅ Ajuste parâmetros se necessário
4. ➡️ **Migre para Oracle** (implementação em produção)

## 🔗 Estrutura de Dados

### FotoInput
```csharp
{
    PID: 1,
    CaminhoArquivo: "C:\\..\\foto001.jpg",
    NomeArquivo: "foto001.jpg",
    DataUpload: DateTime
}
```

### ResultadoAvaliacao
```csharp
{
    PID: 1,
    NomeArquivo: "foto001.jpg",
    CaminhoArquivo: "C:\\..\\foto001.jpg",
    Features: {
        "head_without_covering": 1,
        "eyes_open": 1,
        "no_sunglasses": 1,
        // ... (14 features total)
    },
    Aprovada: true,
    MotivoRejeicao: "",
    TotalFeaturesAvaliadas: 14,
    TotalFeaturesAprovadas: 14,
    TempoProcessamento: 3.2,
    DataAvaliacao: DateTime
}
```

## 📚 Dependências

- **Python.NET (3.0.3)**: Integração C# ↔ Python
- **CsvHelper (30.0.1)**: Geração de CSV
- **Microsoft.Extensions.Configuration**: Leitura de appsettings.json

## 💡 Dicas

1. **Performance**: Compile em Release para melhor performance
2. **Debug**: Use modo Debug para ver mais logs
3. **Organização**: Desabilite `OrganizarFotosPorResultado` se tiver muitas fotos (economiza espaço)
4. **HTML**: O relatório HTML é standalone (pode compartilhar com outros)
5. **CSV**: Importe o CSV no Excel/LibreOffice para análises customizadas

---

**Desenvolvido para teste e validação local do BioGaze antes de deployment em produção.**
