# Quick Start - BioGaze Wrapper

Guia rápido de 3 minutos para começar.

---

## Passo 1: Configure

Execute o assistente:

```bash
configurar.bat
```

---

## Passo 2: Edite appsettings.json

Abra `CSharpApp\appsettings.json` em um editor de texto.

### Encontre a Python DLL:

```bash
python -c "import sys; print(sys.base_prefix + '\\python' + str(sys.version_info.major) + str(sys.version_info.minor) + '.dll')"
```

Copie o caminho e cole em `"PythonDLL"`.

### Configure a pasta de imagens:

```json
"PastaImagens": "C:\\CAMINHO\\PARA\\SUAS\\IMAGENS"
```

### Exemplo de appsettings.json:

```json
{
  "Python": {
    "PythonDLL": "C:\\Users\\SEU_USUARIO\\AppData\\Local\\Programs\\Python\\Python311\\python311.dll",
    "ScriptPath": "../..",
    "ModuleName": "BioGazeWrapper.wrapper.biogaze_wrapper",
    "VirtualEnvPath": "../../.venv"
  },
  "Avaliacao": {
    "PastaImagens": "C:\\Users\\SEU_USUARIO\\Desktop\\MinhasImagens",
    "ArquivoSaidaCSV": "./resultados_biogaze.csv"
  }
}
```

**⚠️ IMPORTANTE:**
- `ScriptPath` e `VirtualEnvPath` **devem ser** `../..` e `../../.venv` (relativos)
- `PythonDLL` e `PastaImagens` **devem ser** caminhos absolutos

---

## Passo 3: Execute

```bash
executar.bat
```

---

## Resultado Esperado

### Console:
```
╔═══════════════════════════════════════════════════════════╗
║   BioGaze - Avaliação de Qualidade de Imagens (C#)      ║
╚═══════════════════════════════════════════════════════════╝

[Python.NET] Inicializando engine Python...
[BioGaze] Inicializando modelos...
[BioGaze] Modelos inicializados com sucesso!

[1/10] Processando foto1.jpg... [OK]
[2/10] Processando foto2.jpg... [REJEITADA]
...
```

### CSV:
Arquivo `CSharpApp\resultados_biogaze.csv` será criado.

---

## ❌ Deu Erro?

### "Python DLL não encontrada"
- Verifique se o caminho em `PythonDLL` está correto
- Use caminho completo/absoluto

### "Módulo não encontrado" ou "No module named 'cv2'"
- Verifique se `VirtualEnvPath` é `../../.venv`
- Verifique se o ambiente virtual do BioGaze existe
- Instale dependências: `pip install -r ../../requirements.txt` (dentro do venv)

### "Pasta de imagens não encontrada"
- Use caminho absoluto em `PastaImagens`
- Verifique se a pasta existe e contém imagens (JPG, PNG, etc.)

---

## 📚 Quer Saber Mais?

Consulte [README.md](README.md) para:
- Documentação completa
- Configuração avançada
- Troubleshooting detalhado
- Como mover/relocar a pasta

---

**Pronto! Agora você pode processar suas imagens! 🚀**
