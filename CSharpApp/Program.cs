using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Configuration;
using AvaliacaoQualidade.ConsoleApp.Models;
using AvaliacaoQualidade.ConsoleApp.Services;

namespace AvaliacaoQualidade.ConsoleApp
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║   BioGaze - Avaliação de Qualidade de Imagens (C#)      ║");
            Console.WriteLine("║   Integração Python.NET                                   ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            try
            {
                // 1. CARREGAR CONFIGURAÇÃO
                var configuracao = CarregarConfiguracao();

                string pythonDll = ResolverCaminho(configuracao["Python:PythonDLL"]);
                string scriptPath = ResolverCaminho(configuracao["Python:ScriptPath"]);
                string moduleName = configuracao["Python:ModuleName"];
                string? virtualEnvPathRaw = configuracao["Python:VirtualEnvPath"];
                string? virtualEnvPath = !string.IsNullOrEmpty(virtualEnvPathRaw) ? ResolverCaminho(virtualEnvPathRaw) : null;
                string pastaImagens = ResolverCaminho(configuracao["Avaliacao:PastaImagens"]);
                string arquivoSaidaCsv = ResolverCaminho(configuracao["Avaliacao:ArquivoSaidaCSV"]);

                Console.WriteLine("[Configuração]");
                Console.WriteLine($"  Python DLL: {pythonDll}");
                Console.WriteLine($"  Script Path: {scriptPath}");
                Console.WriteLine($"  Módulo Python: {moduleName}");
                Console.WriteLine($"  Ambiente Virtual: {virtualEnvPath ?? "(não configurado)"}");
                Console.WriteLine($"  Pasta Imagens: {pastaImagens}");
                Console.WriteLine($"  Arquivo Saída CSV: {arquivoSaidaCsv}");
                Console.WriteLine();

                // 2. VERIFICAR PASTA DE IMAGENS
                if (!Directory.Exists(pastaImagens))
                {
                    Console.WriteLine($"[ERRO] Pasta de imagens não encontrada: {pastaImagens}");
                    Console.WriteLine("[INFO] Criando pasta de exemplo...");
                    Directory.CreateDirectory(pastaImagens);
                    Console.WriteLine($"[INFO] Pasta criada: {pastaImagens}");
                    Console.WriteLine("[INFO] Adicione imagens à pasta e execute novamente.");
                    return;
                }

                // 3. OBTER LISTA DE IMAGENS
                var extensoes = new[] { "*.jpg", "*.jpeg", "*.png", "*.bmp" };
                var imagens = extensoes
                    .SelectMany(ext => Directory.GetFiles(pastaImagens, ext, SearchOption.TopDirectoryOnly))
                    .OrderBy(f => f)
                    .ToList();

                if (!imagens.Any())
                {
                    Console.WriteLine($"[AVISO] Nenhuma imagem encontrada em: {pastaImagens}");
                    Console.WriteLine("[INFO] Formatos aceitos: JPG, JPEG, PNG, BMP");
                    return;
                }

                Console.WriteLine($"[INFO] Encontradas {imagens.Count} imagem(ns) para processar.");
                Console.WriteLine();

                // 4. INICIALIZAR SERVIÇO PYTHON
                PythonAvaliacaoService servico = null;

                try
                {
                    servico = new PythonAvaliacaoService(pythonDll, scriptPath, moduleName, virtualEnvPath);

                    // Obter lista de features
                    var features = servico.ObterNomesFeatures();
                    Console.WriteLine($"[INFO] Features detectadas: {features.Count}");
                    Console.WriteLine($"  {string.Join(", ", features)}");
                    Console.WriteLine();

                    // 5. PROCESSAR IMAGENS
                    var resultados = new List<ResultadoAvaliacao>();
                    int contador = 0;
                    int aprovadas = 0;
                    int rejeitadas = 0;

                    Console.WriteLine("═══════════════════════════════════════════════════════════");
                    Console.WriteLine("[Processamento de Imagens]");
                    Console.WriteLine("═══════════════════════════════════════════════════════════");
                    Console.WriteLine();

                    foreach (var caminhoImagem in imagens)
                    {
                        contador++;
                        string nomeArquivo = Path.GetFileName(caminhoImagem);

                        Console.Write($"[{contador}/{imagens.Count}] Processando {nomeArquivo}... ");

                        try
                        {
                            var resultado = servico.AvaliarImagem(caminhoImagem);
                            resultados.Add(resultado);

                            if (resultado.Aprovada)
                            {
                                aprovadas++;
                                Console.ForegroundColor = ConsoleColor.Green;
                                Console.WriteLine("[OK]");
                                Console.ResetColor();
                            }
                            else
                            {
                                rejeitadas++;
                                Console.ForegroundColor = ConsoleColor.Yellow;
                                Console.WriteLine("[REJEITADA]");
                                Console.ResetColor();

                                if (!string.IsNullOrEmpty(resultado.MotivoRejeicao))
                                {
                                    Console.WriteLine($"     Motivo: {resultado.MotivoRejeicao}");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            rejeitadas++;
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine("[ERRO]");
                            Console.ResetColor();
                            Console.WriteLine($"     {ex.Message}");

                            // Adiciona resultado vazio em caso de erro
                            var resultadoErro = new ResultadoAvaliacao(nomeArquivo);
                            foreach (var feature in features)
                            {
                                resultadoErro.DefinirValorFeature(feature, -1);
                            }
                            resultados.Add(resultadoErro);
                        }
                    }

                    Console.WriteLine();
                    Console.WriteLine("═══════════════════════════════════════════════════════════");

                    // 6. GERAR CSV
                    Console.WriteLine();
                    Console.WriteLine("[Gerando CSV...]");

                    GerarCsv(resultados, arquivoSaidaCsv, features);

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[OK] CSV gerado: {Path.GetFullPath(arquivoSaidaCsv)}");
                    Console.ResetColor();

                    // 7. EXIBIR RESUMO
                    Console.WriteLine();
                    Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
                    Console.WriteLine("║                         RESUMO                            ║");
                    Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
                    Console.WriteLine();
                    Console.WriteLine($"  Total de Imagens:      {imagens.Count}");

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  Imagens Aprovadas:     {aprovadas}");
                    Console.ResetColor();

                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"  Imagens Rejeitadas:    {rejeitadas}");
                    Console.ResetColor();

                    double percentualAprovacao = imagens.Count > 0
                        ? (aprovadas / (double)imagens.Count) * 100
                        : 0;

                    Console.WriteLine($"  Taxa de Aprovação:     {percentualAprovacao:F1}%");
                    Console.WriteLine();

                    // 8. FINALIZAR PYTHON
                    Console.WriteLine("[Finalizando...]");
                    servico.Finalizar();

                    Console.WriteLine();
                    Console.WriteLine("[Concluído!] Pressione qualquer tecla para sair.");
                    Console.ReadKey();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[ERRO FATAL] {ex.Message}");
                    Console.ResetColor();
                    Console.WriteLine();
                    Console.WriteLine($"Stack Trace: {ex.StackTrace}");

                    if (servico != null)
                    {
                        try
                        {
                            servico.Finalizar();
                        }
                        catch { }
                    }

                    Console.WriteLine();
                    Console.WriteLine("Pressione qualquer tecla para sair.");
                    Console.ReadKey();
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERRO CRÍTICO] {ex.Message}");
                Console.ResetColor();
                Console.WriteLine();
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                Console.WriteLine();
                Console.WriteLine("Pressione qualquer tecla para sair.");
                Console.ReadKey();
            }
        }

        /// <summary>
        /// Carrega configuração do appsettings.json
        /// </summary>
        static IConfiguration CarregarConfiguracao()
        {
            // Usa o diretório do executável como base (não o diretório de trabalho atual)
            string basePath = AppContext.BaseDirectory;

            var builder = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            return builder.Build();
        }

        /// <summary>
        /// Resolve um caminho relativo baseado no diretório do executável
        /// </summary>
        /// <param name="relativePath">Caminho relativo (pode conter ..)</param>
        /// <returns>Caminho absoluto resolvido</returns>
        static string ResolverCaminho(string relativePath)
        {
            // Se já for absoluto, retorna como está
            if (Path.IsPathRooted(relativePath))
                return relativePath;

            // Resolve relativo ao diretório do executável
            string basePath = AppContext.BaseDirectory;
            string fullPath = Path.GetFullPath(Path.Combine(basePath, relativePath));

            return fullPath;
        }

        /// <summary>
        /// Gera arquivo CSV com os resultados
        /// </summary>
        static void GerarCsv(List<ResultadoAvaliacao> resultados, string caminhoArquivo, List<string> features)
        {
            using (var writer = new StreamWriter(caminhoArquivo))
            using (var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ","
            }))
            {
                // Escreve cabeçalho
                csv.WriteField("NomeArquivo");

                foreach (var feature in features)
                {
                    csv.WriteField(feature);
                }

                csv.WriteField("Aprovada");
                csv.WriteField("MotivoRejeicao");
                csv.NextRecord();

                // Escreve dados
                foreach (var resultado in resultados)
                {
                    csv.WriteField(resultado.NomeArquivo);

                    foreach (var feature in features)
                    {
                        int valor = resultado.ObterValorFeature(feature);
                        csv.WriteField(valor);
                    }

                    csv.WriteField(resultado.Aprovada);
                    csv.WriteField(resultado.MotivoRejeicao);
                    csv.NextRecord();
                }
            }
        }
    }
}
