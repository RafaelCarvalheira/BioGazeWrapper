using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Python.Runtime;
using BioGazeLocalTest.Models;

namespace BioGazeLocalTest.Services
{
    /// <summary>
    /// Serviço para avaliação de qualidade de imagens usando Python.NET.
    /// Integração com o módulo BioGaze (Python).
    ///
    /// Responsabilidades:
    /// - Inicializar o runtime Python
    /// - Carregar o módulo wrapper Python do BioGaze
    /// - Chamar funções Python: inicializar(), avaliar_imagem(), obter_features()
    /// - Converter dados entre Python e C# (dicts → Dictionary, lists → List)
    ///
    /// IMPORTANTE: Este serviço é singleton (uma única instância do Python por aplicação)
    /// </summary>
    public class PythonAvaliacaoService : IDisposable
    {
        // Lock para garantir thread-safety na inicialização
        private static readonly object _lock = new object();

        // Flag para controlar se Python já foi inicializado (singleton)
        private static bool _pythonInicializado = false;

        // Configurações do Python
        private readonly string _pythonDll;         // Caminho da DLL do Python (ex: C:\Python311\python311.dll)
        private readonly string _scriptPath;        // Pasta onde está o wrapper Python
        private readonly string _moduleName;        // Nome do módulo Python (ex: wrapper.biogaze_wrapper)
        private readonly string? _virtualEnvPath;   // Caminho do ambiente virtual (opcional)

        // Referência ao módulo Python carregado
        private dynamic _moduloPython;
        private bool _moduloCarregado = false;

        /// <summary>
        /// Construtor do serviço de avaliação.
        /// </summary>
        /// <param name="pythonDll">Caminho para python DLL (ex: C:\Python311\python311.dll)</param>
        /// <param name="scriptPath">Caminho para os scripts Python (pasta wrapper/)</param>
        /// <param name="moduleName">Nome do módulo Python (ex: wrapper.biogaze_wrapper)</param>
        /// <param name="virtualEnvPath">Caminho para o ambiente virtual (opcional)</param>
        public PythonAvaliacaoService(string pythonDll, string scriptPath, string moduleName, string? virtualEnvPath = null)
        {
            _pythonDll = pythonDll ?? throw new ArgumentNullException(nameof(pythonDll));
            _scriptPath = scriptPath ?? throw new ArgumentNullException(nameof(scriptPath));
            _moduleName = moduleName ?? throw new ArgumentNullException(nameof(moduleName));
            _virtualEnvPath = virtualEnvPath;

            // Inicializa Python assim que o serviço é criado
            InicializarPython();
        }

        /// <summary>
        /// Inicializa o engine Python (thread-safe, singleton).
        /// Este método garante que o Python seja inicializado apenas uma vez,
        /// mesmo se múltiplas instâncias do serviço forem criadas.
        /// </summary>
        private void InicializarPython()
        {
            lock (_lock)
            {
                // Se Python já foi inicializado, só carrega o módulo
                if (_pythonInicializado)
                {
                    Console.WriteLine("[Python.NET] Engine já inicializado.");
                    CarregarModulo();
                    return;
                }

                try
                {
                    Console.WriteLine("[Python.NET] Inicializando engine Python...");

                    // PASSO 1: Verifica se a DLL do Python existe
                    if (!File.Exists(_pythonDll))
                    {
                        throw new FileNotFoundException($"Python DLL não encontrada: {_pythonDll}");
                    }

                    // PASSO 2: Define o caminho da DLL do Python
                    Runtime.PythonDLL = _pythonDll;

                    // PASSO 3: Inicializa o Python engine
                    PythonEngine.Initialize();

                    Console.WriteLine("[Python.NET] ✓ Engine Python inicializado com sucesso!");
                    _pythonInicializado = true;

                    // PASSO 4: Carrega o módulo BioGaze
                    CarregarModulo();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERRO] Falha ao inicializar Python: {ex.Message}");
                    Console.WriteLine($"[ERRO] Stack trace: {ex.StackTrace}");
                    throw;
                }
            }
        }

        /// <summary>
        /// Carrega o módulo Python do BioGaze e inicializa os modelos de deep learning.
        /// </summary>
        private void CarregarModulo()
        {
            if (_moduloCarregado)
                return;

            try
            {
                using (Py.GIL()) // GIL = Global Interpreter Lock (necessário para chamar Python)
                {
                    Console.WriteLine($"[Python.NET] Carregando módulo '{_moduleName}'...");

                    // PASSO 1: Importa sys para manipular sys.path
                    dynamic sys = Py.Import("sys");

                    // PASSO 2: Se ambiente virtual foi especificado, adiciona site-packages
                    if (!string.IsNullOrEmpty(_virtualEnvPath) && Directory.Exists(_virtualEnvPath))
                    {
                        Console.WriteLine($"[Python.NET] Configurando ambiente virtual: {_virtualEnvPath}");

                        // Adiciona site-packages do venv ao sys.path
                        string sitePackages = Path.Combine(_virtualEnvPath, "Lib", "site-packages");

                        if (Directory.Exists(sitePackages))
                        {
                            string sitePackagesPath = sitePackages.Replace("\\", "/");
                            sys.path.insert(0, sitePackagesPath);
                            Console.WriteLine($"[Python.NET] ✓ Adicionado site-packages: {sitePackagesPath}");
                        }
                        else
                        {
                            Console.WriteLine($"[AVISO] site-packages não encontrado em: {sitePackages}");
                        }
                    }

                    // PASSO 3: Adiciona pasta dos scripts ao sys.path
                    string fullScriptPath = Path.GetFullPath(_scriptPath);

                    if (!Directory.Exists(fullScriptPath))
                    {
                        throw new DirectoryNotFoundException($"Pasta de scripts não encontrada: {fullScriptPath}");
                    }

                    string pathToAdd = fullScriptPath.Replace("\\", "/");
                    sys.path.insert(0, pathToAdd);
                    Console.WriteLine($"[Python.NET] ✓ Adicionado ao sys.path: {pathToAdd}");

                    // PASSO 3.5: Adiciona pasta do BioGaze original ao sys.path (para config.py e módulos)
                    string biogazePath = Path.Combine(Path.GetDirectoryName(fullScriptPath), "BioGaze");
                    if (Directory.Exists(biogazePath))
                    {
                        string biogazePathNormalized = biogazePath.Replace("\\", "/");
                        sys.path.insert(0, biogazePathNormalized);
                        Console.WriteLine($"[Python.NET] ✓ Adicionado BioGaze ao sys.path: {biogazePathNormalized}");
                    }
                    else
                    {
                        Console.WriteLine($"[AVISO] Pasta BioGaze não encontrada em: {biogazePath}");
                        Console.WriteLine($"[AVISO] O wrapper pode falhar ao importar módulos do BioGaze (config, detectors, etc.)");
                    }

                    // PASSO 4: Importa o módulo BioGaze
                    _moduloPython = Py.Import(_moduleName);
                    Console.WriteLine($"[Python.NET] ✓ Módulo '{_moduleName}' carregado!");

                    // PASSO 5: Inicializa o BioGaze (carrega os modelos de deep learning)
                    Console.WriteLine("[BioGaze] Inicializando modelos de deep learning...");
                    Console.WriteLine("[BioGaze] Isso pode demorar 1-2 minutos...");
                    _moduloPython.inicializar();
                    Console.WriteLine("[BioGaze] ✓ Modelos inicializados!\n");

                    _moduloCarregado = true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERRO] Falha ao carregar módulo Python: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Avalia uma imagem e retorna o resultado.
        /// Esta é a função principal que você vai chamar para processar fotos.
        /// </summary>
        /// <param name="foto">Objeto FotoInput com os dados da foto</param>
        /// <returns>ResultadoAvaliacao com os resultados das 14 features</returns>
        public ResultadoAvaliacao AvaliarImagem(FotoInput foto)
        {
            if (!_moduloCarregado)
            {
                throw new InvalidOperationException("Módulo Python não foi carregado. Inicialize o serviço primeiro.");
            }

            if (!File.Exists(foto.CaminhoArquivo))
            {
                throw new FileNotFoundException($"Imagem não encontrada: {foto.CaminhoArquivo}");
            }

            // Cria objeto de resultado
            var resultado = new ResultadoAvaliacao(foto.PID, foto.NomeArquivo, foto.CaminhoArquivo);

            try
            {
                using (Py.GIL()) // Sempre adquire GIL antes de chamar Python
                {
                    // CHAMA A FUNÇÃO PYTHON: avaliar_imagem(caminho)
                    // Retorna um dicionário Python com as 14 features
                    dynamic resultadoPython = _moduloPython.avaliar_imagem(foto.CaminhoArquivo);

                    // Converte dicionário Python → Dictionary C#
                    var features = ConverterDicionarioPython(resultadoPython);

                    resultado.Features = features;
                }
            }
            catch (PythonException ex)
            {
                // Erro específico do Python
                Console.WriteLine($"[ERRO Python] Falha ao avaliar {foto.NomeArquivo}: {ex.Message}");

                // Em caso de erro, retorna resultado com todas features em -1
                var featuresDefault = ObterNomesFeatures();
                foreach (var feature in featuresDefault)
                {
                    resultado.DefinirValorFeature(feature, -1);
                }
            }
            catch (Exception ex)
            {
                // Erro geral
                Console.WriteLine($"[ERRO] Falha ao avaliar {foto.NomeArquivo}: {ex.Message}");

                // Em caso de erro, retorna resultado com todas features em -1
                var featuresDefault = ObterNomesFeatures();
                foreach (var feature in featuresDefault)
                {
                    resultado.DefinirValorFeature(feature, -1);
                }
            }

            return resultado;
        }

        /// <summary>
        /// Converte um dicionário Python para Dictionary C#.
        /// Python dict → C# Dictionary<string, int>
        /// </summary>
        private Dictionary<string, int> ConverterDicionarioPython(dynamic dictPython)
        {
            var resultado = new Dictionary<string, int>();

            try
            {
                using (Py.GIL())
                {
                    // Itera sobre as chaves do dicionário Python
                    foreach (PyObject key in dictPython.keys())
                    {
                        string chave = key.ToString();
                        int valor = dictPython[key].As<int>();
                        resultado[chave] = valor;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERRO] Falha ao converter dicionário Python: {ex.Message}");
            }

            return resultado;
        }

        /// <summary>
        /// Obtém a lista de nomes de features do módulo Python.
        /// Chama a função Python: obter_features()
        /// </summary>
        /// <returns>Lista de nomes das 14 features</returns>
        public List<string> ObterNomesFeatures()
        {
            var features = new List<string>();

            try
            {
                if (!_moduloCarregado)
                    return ObterNomesFeaturesDefault();

                using (Py.GIL())
                {
                    // CHAMA A FUNÇÃO PYTHON: obter_features()
                    dynamic listaFeatures = _moduloPython.obter_features();

                    // Converte lista Python → List C#
                    foreach (PyObject item in listaFeatures)
                    {
                        features.Add(item.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AVISO] Falha ao obter features do Python: {ex.Message}");
                Console.WriteLine("[AVISO] Usando lista de features padrão.");
                return ObterNomesFeaturesDefault();
            }

            return features;
        }

        /// <summary>
        /// Retorna lista padrão de features (fallback).
        /// Usado se a chamada Python falhar.
        /// </summary>
        private List<string> ObterNomesFeaturesDefault()
        {
            return new List<string>
            {
                "head_without_covering",
                "eyes_open",
                "no_sunglasses",
                "no_posterization",
                "gaze_in_camera",
                "neutral_expression",
                "in_focus",
                "correct_exposure",
                "no_makeup",
                "no_pixelation",
                "frontal_pose",
                "correct_saturation",
                "uniform_background",
                "uniform_face_lighting"
            };
        }

        /// <summary>
        /// Finaliza o engine Python gracefully.
        /// IMPORTANTE: Chame isso apenas no final da aplicação!
        /// </summary>
        public void Finalizar()
        {
            lock (_lock)
            {
                if (_pythonInicializado)
                {
                    try
                    {
                        Console.WriteLine("\n[Python.NET] Finalizando engine Python...");

                        // Libera referências ao módulo
                        _moduloPython = null;
                        _moduloCarregado = false;

                        // Shutdown do Python engine
                        PythonEngine.Shutdown();

                        _pythonInicializado = false;

                        Console.WriteLine("[Python.NET] ✓ Engine Python finalizado.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[AVISO] Erro ao finalizar Python: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Implementação do IDisposable.
        /// Não finalizamos Python automaticamente no Dispose porque queremos
        /// controlar manualmente quando o Python é finalizado.
        /// </summary>
        public void Dispose()
        {
            // Não chama Finalizar() automaticamente
            // O Python deve durar toda a execução da aplicação
        }
    }
}
