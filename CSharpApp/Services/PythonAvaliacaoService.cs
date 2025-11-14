using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Python.Runtime;
using AvaliacaoQualidade.ConsoleApp.Models;

namespace AvaliacaoQualidade.ConsoleApp.Services
{
    /// <summary>
    /// Serviço para avaliação de qualidade de imagens usando Python.NET
    /// Integração com o módulo BioGaze
    /// </summary>
    public class PythonAvaliacaoService : IDisposable
    {
        private static readonly object _lock = new object();
        private static bool _pythonInicializado = false;

        private readonly string _pythonDll;
        private readonly string _scriptPath;
        private readonly string _moduleName;
        private readonly string? _virtualEnvPath;

        private dynamic _moduloPython;
        private bool _moduloCarregado = false;

        /// <summary>
        /// Construtor do serviço de avaliação
        /// </summary>
        /// <param name="pythonDll">Caminho para python DLL (ex: C:\Python39\python39.dll)</param>
        /// <param name="scriptPath">Caminho para os scripts Python</param>
        /// <param name="moduleName">Nome do módulo Python (ex: biogaze_wrapper)</param>
        /// <param name="virtualEnvPath">Caminho para o ambiente virtual (opcional)</param>
        public PythonAvaliacaoService(string pythonDll, string scriptPath, string moduleName, string? virtualEnvPath = null)
        {
            _pythonDll = pythonDll ?? throw new ArgumentNullException(nameof(pythonDll));
            _scriptPath = scriptPath ?? throw new ArgumentNullException(nameof(scriptPath));
            _moduleName = moduleName ?? throw new ArgumentNullException(nameof(moduleName));
            _virtualEnvPath = virtualEnvPath;

            InicializarPython();
        }

        /// <summary>
        /// Inicializa o engine Python (thread-safe, singleton)
        /// </summary>
        private void InicializarPython()
        {
            lock (_lock)
            {
                if (_pythonInicializado)
                {
                    Console.WriteLine("[Python.NET] Engine já inicializado.");
                    CarregarModulo();
                    return;
                }

                try
                {
                    Console.WriteLine("[Python.NET] Inicializando engine Python...");

                    // Verifica se DLL existe
                    if (!File.Exists(_pythonDll))
                    {
                        throw new FileNotFoundException($"Python DLL não encontrada: {_pythonDll}");
                    }

                    // Define caminho da DLL
                    Runtime.PythonDLL = _pythonDll;

                    // Inicializa o Python engine
                    PythonEngine.Initialize();

                    Console.WriteLine("[Python.NET] Engine Python inicializado com sucesso!");
                    _pythonInicializado = true;

                    // Carrega o módulo após inicializar
                    CarregarModulo();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERRO] Falha ao inicializar Python: {ex.Message}");
                    throw;
                }
            }
        }

        /// <summary>
        /// Carrega o módulo Python do BioGaze
        /// </summary>
        private void CarregarModulo()
        {
            if (_moduloCarregado)
                return;

            try
            {
                using (Py.GIL())
                {
                    Console.WriteLine($"[Python.NET] Carregando módulo '{_moduleName}'...");

                    // Adiciona o caminho dos scripts ao sys.path
                    dynamic sys = Py.Import("sys");

                    // Se ambiente virtual foi especificado, adiciona site-packages ao sys.path
                    if (!string.IsNullOrEmpty(_virtualEnvPath) && Directory.Exists(_virtualEnvPath))
                    {
                        Console.WriteLine($"[Python.NET] Configurando ambiente virtual: {_virtualEnvPath}");

                        // Adiciona site-packages do ambiente virtual
                        string sitePackages = Path.Combine(_virtualEnvPath, "Lib", "site-packages");

                        if (Directory.Exists(sitePackages))
                        {
                            string sitePackagesPath = sitePackages.Replace("\\", "/");
                            sys.path.insert(0, sitePackagesPath);
                            Console.WriteLine($"[Python.NET] Adicionado site-packages do venv: {sitePackagesPath}");
                        }
                        else
                        {
                            Console.WriteLine($"[AVISO] site-packages não encontrado em: {sitePackages}");
                        }
                    }

                    string fullScriptPath = Path.GetFullPath(_scriptPath);

                    if (!Directory.Exists(fullScriptPath))
                    {
                        throw new DirectoryNotFoundException($"Pasta de scripts não encontrada: {fullScriptPath}");
                    }

                    // Adiciona ao sys.path se ainda não estiver lá
                    string pathToAdd = fullScriptPath.Replace("\\", "/");
                    sys.path.insert(0, pathToAdd);

                    Console.WriteLine($"[Python.NET] Adicionado ao sys.path: {pathToAdd}");

                    // Importa o módulo
                    _moduloPython = Py.Import(_moduleName);

                    Console.WriteLine($"[Python.NET] Módulo '{_moduleName}' carregado com sucesso!");

                    // Inicializa o BioGaze (carrega os modelos)
                    Console.WriteLine("[BioGaze] Inicializando modelos de deep learning...");
                    _moduloPython.inicializar();
                    Console.WriteLine("[BioGaze] Modelos inicializados!");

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
        /// Avalia uma imagem e retorna o resultado
        /// </summary>
        /// <param name="caminhoImagem">Caminho completo para a imagem</param>
        /// <returns>ResultadoAvaliacao com os resultados das features</returns>
        public ResultadoAvaliacao AvaliarImagem(string caminhoImagem)
        {
            if (!_moduloCarregado)
            {
                throw new InvalidOperationException("Módulo Python não foi carregado. Inicialize o serviço primeiro.");
            }

            if (!File.Exists(caminhoImagem))
            {
                throw new FileNotFoundException($"Imagem não encontrada: {caminhoImagem}");
            }

            string nomeArquivo = Path.GetFileName(caminhoImagem);
            var resultado = new ResultadoAvaliacao(nomeArquivo);

            try
            {
                using (Py.GIL())
                {
                    // Chama a função Python avaliar_imagem
                    dynamic resultadoPython = _moduloPython.avaliar_imagem(caminhoImagem);

                    // Converte o dicionário Python para Dictionary C#
                    var features = ConverterDicionarioPython(resultadoPython);

                    resultado.Features = features;
                }
            }
            catch (PythonException ex)
            {
                Console.WriteLine($"[ERRO Python] Falha ao avaliar {nomeArquivo}: {ex.Message}");

                // Em caso de erro, retorna resultado com todas features em -1
                var featuresDefault = ObterNomesFeatures();
                foreach (var feature in featuresDefault)
                {
                    resultado.DefinirValorFeature(feature, -1);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERRO] Falha ao avaliar {nomeArquivo}: {ex.Message}");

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
        /// Converte um dicionário Python para Dictionary C#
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
        /// Obtém a lista de nomes de features do módulo Python
        /// </summary>
        /// <returns>Lista de nomes das features</returns>
        public List<string> ObterNomesFeatures()
        {
            var features = new List<string>();

            try
            {
                if (!_moduloCarregado)
                    return ObterNomesFeaturesDefault();

                using (Py.GIL())
                {
                    // Chama a função Python obter_features
                    dynamic listaFeatures = _moduloPython.obter_features();

                    // Converte lista Python para List C#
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
        /// Retorna lista padrão de features (fallback)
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
        /// Finaliza o engine Python gracefully
        /// </summary>
        public void Finalizar()
        {
            lock (_lock)
            {
                if (_pythonInicializado)
                {
                    try
                    {
                        Console.WriteLine("[Python.NET] Finalizando engine Python...");

                        // Libera referências ao módulo
                        _moduloPython = null;
                        _moduloCarregado = false;

                        // Shutdown do Python engine
                        PythonEngine.Shutdown();

                        _pythonInicializado = false;

                        Console.WriteLine("[Python.NET] Engine Python finalizado.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[AVISO] Erro ao finalizar Python: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Implementação do IDisposable
        /// </summary>
        public void Dispose()
        {
            // Não chama Finalizar() automaticamente no Dispose
            // pois queremos controlar manualmente quando o Python é finalizado
            // (ele é singleton e deve durar toda a execução)
        }
    }
}
