using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Configuration;
using BioGazeLocalTest.Models;
using BioGazeLocalTest.Services;

namespace BioGazeLocalTest
{
    /// <summary>
    /// Programa principal para teste local do BioGaze.
    ///
    /// FLUXO DE EXECUÇÃO:
    /// 1. Carrega configurações do appsettings.json
    /// 2. Busca fotos na pasta de entrada
    /// 3. Inicializa serviço Python (carrega modelos ML)
    /// 4. Processa cada foto individualmente
    /// 5. Gera CSV com resultados
    /// 6. Gera relatório HTML interativo
    /// 7. (Opcional) Organiza fotos em pastas aprovadas/rejeitadas
    /// 8. Abre relatório HTML no navegador
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║       BioGaze Local Test - Avaliação de Qualidade       ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            try
            {
                // ═══════════════════════════════════════════════════════════
                // ETAPA 1: CARREGAR CONFIGURAÇÕES
                // ═══════════════════════════════════════════════════════════
                Console.WriteLine("📋 [1/7] Carregando configurações...");

                var configuration = CarregarConfiguracoes();

                // Lê configurações do appsettings.json
                var config = new
                {
                    PastaInput = configuration["Input:PastaFotos"],
                    BuscaRecursiva = bool.Parse(configuration["Input:BuscaRecursiva"] ?? "false"),

                    PastaOutput = configuration["Output:PastaBase"],
                    ArquivoCsv = configuration["Output:ArquivoCsv"],
                    ArquivoHtml = configuration["Output:ArquivoHtml"],
                    ArquivoResumo = configuration["Output:ArquivoResumo"],
                    OrganizarFotos = bool.Parse(configuration["Output:OrganizarFotosPorResultado"] ?? "false"),
                    AbrirHtmlAutomaticamente = bool.Parse(configuration["Output:AbrirHtmlAutomaticamente"] ?? "true"),

                    PythonDll = configuration["Python:PythonDLL"],
                    ScriptPath = configuration["Python:ScriptPath"],
                    ModuleName = configuration["Python:ModuleName"],
                    VirtualEnvPath = configuration["Python:VirtualEnvPath"]
                };

                Console.WriteLine($"  ✓ Pasta de entrada: {config.PastaInput}");
                Console.WriteLine($"  ✓ Pasta de saída: {config.PastaOutput}");
                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // ETAPA 2: BUSCAR FOTOS
                // ═══════════════════════════════════════════════════════════
                Console.WriteLine("📁 [2/7] Buscando fotos para processar...");

                var fileService = new FileService();
                var fotos = fileService.BuscarFotos(config.PastaInput, config.BuscaRecursiva);

                if (fotos.Count == 0)
                {
                    Console.WriteLine("❌ ERRO: Nenhuma foto encontrada na pasta especificada!");
                    Console.WriteLine($"   Verifique se existem arquivos .jpg, .jpeg, .png ou .bmp em: {config.PastaInput}");
                    Console.WriteLine("\nPressione qualquer tecla para sair...");
                    Console.ReadKey();
                    return;
                }

                Console.WriteLine($"  ✓ Total de fotos encontradas: {fotos.Count}");
                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // ETAPA 3: INICIALIZAR PYTHON E BIOGAZE
                // ═══════════════════════════════════════════════════════════
                Console.WriteLine("🐍 [3/7] Inicializando Python e modelos BioGaze...");
                Console.WriteLine("  (Isso pode demorar 1-2 minutos na primeira vez)");
                Console.WriteLine();

                var pythonService = new PythonAvaliacaoService(
                    config.PythonDll,
                    config.ScriptPath,
                    config.ModuleName,
                    config.VirtualEnvPath
                );

                Console.WriteLine("  ✓ Python inicializado com sucesso!");
                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // ETAPA 4: PROCESSAR FOTOS
                // ═══════════════════════════════════════════════════════════
                Console.WriteLine($"🔄 [4/7] Processando {fotos.Count} fotos...");
                Console.WriteLine("─────────────────────────────────────────────────────────");

                var resultados = ProcessarFotos(fotos, pythonService);

                Console.WriteLine("─────────────────────────────────────────────────────────");
                Console.WriteLine($"  ✓ Processamento concluído!");
                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // ETAPA 5: GERAR CSV
                // ═══════════════════════════════════════════════════════════
                Console.WriteLine("💾 [5/7] Gerando arquivo CSV...");

                var csvService = new CsvService();
                var caminhoCompletoCsv = Path.Combine(config.PastaOutput, config.ArquivoCsv);
                csvService.SalvarResultados(caminhoCompletoCsv, resultados);

                // Gera também o resumo estatístico
                var caminhoCompletoResumo = Path.Combine(config.PastaOutput, config.ArquivoResumo);
                csvService.SalvarResumoEstatistico(caminhoCompletoResumo, resultados);

                Console.WriteLine($"  ✓ CSV salvo em: {caminhoCompletoCsv}");
                Console.WriteLine($"  ✓ Resumo salvo em: {caminhoCompletoResumo}");
                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // ETAPA 6: GERAR RELATÓRIO HTML
                // ═══════════════════════════════════════════════════════════
                Console.WriteLine("🌐 [6/7] Gerando relatório HTML...");

                var relatorioService = new RelatorioHtmlService();
                var caminhoCompletoHtml = Path.Combine(config.PastaOutput, config.ArquivoHtml);
                relatorioService.GerarRelatorio(caminhoCompletoHtml, resultados);

                Console.WriteLine($"  ✓ HTML salvo em: {caminhoCompletoHtml}");
                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // ETAPA 7: ORGANIZAR FOTOS (OPCIONAL)
                // ═══════════════════════════════════════════════════════════
                if (config.OrganizarFotos)
                {
                    Console.WriteLine("📂 [7/7] Organizando fotos por resultado...");
                    fileService.OrganizarFotosPorResultado(resultados, config.PastaOutput);
                    Console.WriteLine("  ✓ Fotos organizadas!");
                }
                else
                {
                    Console.WriteLine("⏭️  [7/7] Organização de fotos desabilitada (pulando)");
                }

                Console.WriteLine();

                // ═══════════════════════════════════════════════════════════
                // RESUMO FINAL
                // ═══════════════════════════════════════════════════════════
                ExibirResumoFinal(resultados);

                // ═══════════════════════════════════════════════════════════
                // FINALIZAR PYTHON
                // ═══════════════════════════════════════════════════════════
                pythonService.Finalizar();

                // ═══════════════════════════════════════════════════════════
                // ABRIR HTML NO NAVEGADOR
                // ═══════════════════════════════════════════════════════════
                if (config.AbrirHtmlAutomaticamente)
                {
                    Console.WriteLine("\n🌐 Abrindo relatório HTML no navegador...");
                    AbrirArquivoNoNavegador(caminhoCompletoHtml);
                }

                Console.WriteLine("\n✅ PROCESSO CONCLUÍDO COM SUCESSO!");
                Console.WriteLine("\nPressione qualquer tecla para sair...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                Console.WriteLine("❌ ERRO CRÍTICO!");
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                Console.WriteLine($"Mensagem: {ex.Message}");
                Console.WriteLine($"\nStack Trace:\n{ex.StackTrace}");
                Console.WriteLine("═══════════════════════════════════════════════════════════");
                Console.WriteLine("\nPressione qualquer tecla para sair...");
                Console.ReadKey();
            }
        }

        /// <summary>
        /// Carrega configurações do arquivo appsettings.json
        /// </summary>
        static IConfiguration CarregarConfiguracoes()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            return builder.Build();
        }

        /// <summary>
        /// Processa todas as fotos e retorna lista de resultados.
        /// Exibe progresso no console para cada foto.
        /// </summary>
        static List<ResultadoAvaliacao> ProcessarFotos(List<FotoInput> fotos, PythonAvaliacaoService pythonService)
        {
            var resultados = new List<ResultadoAvaliacao>();
            int total = fotos.Count;
            int atual = 0;

            foreach (var foto in fotos)
            {
                atual++;

                try
                {
                    // Exibe progresso
                    Console.Write($"[{atual}/{total}] Processando {foto.NomeArquivo}... ");

                    // Marca início do processamento
                    var inicio = Stopwatch.StartNew();

                    // CHAMA O PYTHON PARA AVALIAR A IMAGEM
                    var resultado = pythonService.AvaliarImagem(foto);

                    // Calcula tempo de processamento
                    inicio.Stop();
                    resultado.TempoProcessamento = inicio.Elapsed.TotalSeconds;

                    // Adiciona à lista
                    resultados.Add(resultado);

                    // Exibe resultado no console com cores
                    if (resultado.Aprovada)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("✅ APROVADA");
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write("❌ REJEITADA");
                    }

                    Console.ResetColor();
                    Console.WriteLine($" ({resultado.TempoProcessamento:F2}s)");
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"❌ ERRO: {ex.Message}");
                    Console.ResetColor();

                    // Adiciona resultado com erro (todas features -1)
                    var resultadoErro = new ResultadoAvaliacao(foto.PID, foto.NomeArquivo, foto.CaminhoArquivo);
                    var features = pythonService.ObterNomesFeatures();
                    foreach (var feature in features)
                    {
                        resultadoErro.DefinirValorFeature(feature, -1);
                    }
                    resultados.Add(resultadoErro);
                }
            }

            return resultados;
        }

        /// <summary>
        /// Exibe resumo final com estatísticas no console
        /// </summary>
        static void ExibirResumoFinal(List<ResultadoAvaliacao> resultados)
        {
            int total = resultados.Count;
            int aprovadas = resultados.Count(r => r.Aprovada);
            int rejeitadas = total - aprovadas;
            double percentualAprovacao = total > 0 ? (aprovadas * 100.0 / total) : 0;
            double tempoMedio = resultados.Count > 0 ? resultados.Average(r => r.TempoProcessamento) : 0;
            double tempoTotal = resultados.Sum(r => r.TempoProcessamento);

            Console.WriteLine();
            Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                    RESUMO FINAL                          ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine($"  📊 Total de fotos processadas:    {total}");
            Console.WriteLine();

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  ✅ Fotos aprovadas:                {aprovadas} ({percentualAprovacao:F1}%)");
            Console.ResetColor();

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  ❌ Fotos rejeitadas:               {rejeitadas} ({100 - percentualAprovacao:F1}%)");
            Console.ResetColor();

            Console.WriteLine();
            Console.WriteLine($"  ⏱️  Tempo médio por foto:          {tempoMedio:F2}s");
            Console.WriteLine($"  ⏱️  Tempo total de processamento:  {tempoTotal:F2}s ({tempoTotal / 60:F1} min)");
            Console.WriteLine();

            // Mostra features que mais falharam
            var featuresFalharam = resultados
                .SelectMany(r => r.FeaturesFalharam)
                .GroupBy(f => f)
                .Select(g => new { Feature = g.Key, Count = g.Count() })
                .OrderByDescending(f => f.Count)
                .Take(5)
                .ToList();

            if (featuresFalharam.Count > 0)
            {
                Console.WriteLine("  📉 Features que mais falharam:");
                foreach (var feature in featuresFalharam)
                {
                    Console.WriteLine($"     {feature.Count,3}x - {feature.Feature}");
                }
                Console.WriteLine();
            }
        }

        /// <summary>
        /// Abre um arquivo HTML no navegador padrão do sistema
        /// </summary>
        static void AbrirArquivoNoNavegador(string caminhoArquivo)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = caminhoArquivo,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AVISO] Não foi possível abrir o navegador: {ex.Message}");
                Console.WriteLine($"[AVISO] Abra manualmente o arquivo: {caminhoArquivo}");
            }
        }
    }
}
