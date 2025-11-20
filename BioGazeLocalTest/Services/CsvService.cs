using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;
using CsvHelper.Configuration;
using BioGazeLocalTest.Models;

namespace BioGazeLocalTest.Services
{
    /// <summary>
    /// Serviço responsável por gerar arquivos CSV com os resultados das avaliações.
    /// Usa a biblioteca CsvHelper para facilitar a escrita.
    ///
    /// Formato do CSV gerado:
    /// - PID, NomeArquivo, CaminhoArquivo, DataAvaliacao, TempoProcessamento
    /// - 14 colunas para cada feature
    /// - Aprovada (True/False)
    /// - MotivoRejeicao
    /// </summary>
    public class CsvService
    {
        /// <summary>
        /// Classe interna que representa uma linha do CSV.
        /// Usada pelo CsvHelper para mapear os dados.
        /// </summary>
        private class ResultadoCsvRecord
        {
            public int PID { get; set; }
            public string NomeArquivo { get; set; } = string.Empty;
            public string CaminhoArquivo { get; set; } = string.Empty;
            public DateTime DataAvaliacao { get; set; }
            public double TempoProcessamento { get; set; }

            // 14 features do BioGaze
            public int head_without_covering { get; set; }
            public int eyes_open { get; set; }
            public int no_sunglasses { get; set; }
            public int no_posterization { get; set; }
            public int gaze_in_camera { get; set; }
            public int neutral_expression { get; set; }
            public int in_focus { get; set; }
            public int correct_exposure { get; set; }
            public int no_makeup { get; set; }
            public int no_pixelation { get; set; }
            public int frontal_pose { get; set; }
            public int correct_saturation { get; set; }
            public int uniform_background { get; set; }
            public int uniform_face_lighting { get; set; }

            public bool Aprovada { get; set; }
            public string MotivoRejeicao { get; set; } = string.Empty;
            public int TotalFeaturesAvaliadas { get; set; }
            public int TotalFeaturesAprovadas { get; set; }
        }

        /// <summary>
        /// Salva uma lista de resultados em arquivo CSV.
        /// </summary>
        /// <param name="caminhoArquivo">Caminho completo do arquivo CSV a ser criado</param>
        /// <param name="resultados">Lista de resultados da avaliação</param>
        public void SalvarResultados(string caminhoArquivo, List<ResultadoAvaliacao> resultados)
        {
            Console.WriteLine($"\n[CsvService] Salvando resultados em CSV...");
            Console.WriteLine($"[CsvService] Arquivo: {caminhoArquivo}");

            try
            {
                // Cria pasta se não existir
                var diretorio = Path.GetDirectoryName(caminhoArquivo);
                if (!string.IsNullOrEmpty(diretorio) && !Directory.Exists(diretorio))
                {
                    Directory.CreateDirectory(diretorio);
                }

                // Converte ResultadoAvaliacao para ResultadoCsvRecord
                var records = resultados.Select(r => ConverterParaCsvRecord(r)).ToList();

                // Configuração do CsvHelper
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    Delimiter = ",",  // Separador por vírgula
                    HasHeaderRecord = true,  // Primeira linha tem cabeçalhos
                    NewLine = "\r\n"  // Quebra de linha Windows
                };

                // Escreve o CSV
                using var writer = new StreamWriter(caminhoArquivo);
                using var csv = new CsvWriter(writer, config);

                csv.WriteRecords(records);

                Console.WriteLine($"[CsvService] ✓ CSV salvo com sucesso!");
                Console.WriteLine($"[CsvService] Total de registros: {records.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERRO] Falha ao salvar CSV: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Converte um objeto ResultadoAvaliacao para ResultadoCsvRecord.
        /// Extrai os valores das 14 features e preenche o record.
        /// </summary>
        private ResultadoCsvRecord ConverterParaCsvRecord(ResultadoAvaliacao resultado)
        {
            var record = new ResultadoCsvRecord
            {
                PID = resultado.PID,
                NomeArquivo = resultado.NomeArquivo,
                CaminhoArquivo = resultado.CaminhoArquivo,
                DataAvaliacao = resultado.DataAvaliacao,
                TempoProcessamento = resultado.TempoProcessamento,
                Aprovada = resultado.Aprovada,
                MotivoRejeicao = resultado.MotivoRejeicao,
                TotalFeaturesAvaliadas = resultado.TotalFeaturesAvaliadas,
                TotalFeaturesAprovadas = resultado.TotalFeaturesAprovadas
            };

            // Extrai valores das 14 features
            record.head_without_covering = resultado.ObterValorFeature("head_without_covering");
            record.eyes_open = resultado.ObterValorFeature("eyes_open");
            record.no_sunglasses = resultado.ObterValorFeature("no_sunglasses");
            record.no_posterization = resultado.ObterValorFeature("no_posterization");
            record.gaze_in_camera = resultado.ObterValorFeature("gaze_in_camera");
            record.neutral_expression = resultado.ObterValorFeature("neutral_expression");
            record.in_focus = resultado.ObterValorFeature("in_focus");
            record.correct_exposure = resultado.ObterValorFeature("correct_exposure");
            record.no_makeup = resultado.ObterValorFeature("no_makeup");
            record.no_pixelation = resultado.ObterValorFeature("no_pixelation");
            record.frontal_pose = resultado.ObterValorFeature("frontal_pose");
            record.correct_saturation = resultado.ObterValorFeature("correct_saturation");
            record.uniform_background = resultado.ObterValorFeature("uniform_background");
            record.uniform_face_lighting = resultado.ObterValorFeature("uniform_face_lighting");

            return record;
        }

        /// <summary>
        /// Gera um resumo estatístico e salva em arquivo TXT.
        /// Complementa o CSV com informações agregadas.
        /// </summary>
        /// <param name="caminhoArquivo">Caminho do arquivo TXT</param>
        /// <param name="resultados">Lista de resultados</param>
        public void SalvarResumoEstatistico(string caminhoArquivo, List<ResultadoAvaliacao> resultados)
        {
            Console.WriteLine($"\n[CsvService] Gerando resumo estatístico...");

            try
            {
                using var writer = new StreamWriter(caminhoArquivo);

                writer.WriteLine("═══════════════════════════════════════════════════════");
                writer.WriteLine("        RESUMO ESTATÍSTICO - AVALIAÇÃO BIOGAZE        ");
                writer.WriteLine("═══════════════════════════════════════════════════════");
                writer.WriteLine();
                writer.WriteLine($"Data/Hora: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
                writer.WriteLine();

                // Estatísticas gerais
                int total = resultados.Count;
                int aprovadas = resultados.Count(r => r.Aprovada);
                int rejeitadas = total - aprovadas;
                double percentualAprovadas = total > 0 ? (aprovadas * 100.0 / total) : 0;
                double percentualRejeitadas = total > 0 ? (rejeitadas * 100.0 / total) : 0;

                writer.WriteLine("─────────────────────────────────────────────────────");
                writer.WriteLine("ESTATÍSTICAS GERAIS");
                writer.WriteLine("─────────────────────────────────────────────────────");
                writer.WriteLine($"Total de Fotos Avaliadas:     {total}");
                writer.WriteLine($"Fotos Aprovadas:              {aprovadas} ({percentualAprovadas:F1}%)");
                writer.WriteLine($"Fotos Rejeitadas:             {rejeitadas} ({percentualRejeitadas:F1}%)");
                writer.WriteLine();

                // Tempo de processamento
                if (resultados.Count > 0)
                {
                    double tempoMedio = resultados.Average(r => r.TempoProcessamento);
                    double tempoTotal = resultados.Sum(r => r.TempoProcessamento);
                    double tempoMin = resultados.Min(r => r.TempoProcessamento);
                    double tempoMax = resultados.Max(r => r.TempoProcessamento);

                    writer.WriteLine("─────────────────────────────────────────────────────");
                    writer.WriteLine("TEMPO DE PROCESSAMENTO");
                    writer.WriteLine("─────────────────────────────────────────────────────");
                    writer.WriteLine($"Tempo Médio por Foto:         {tempoMedio:F2}s");
                    writer.WriteLine($"Tempo Total:                  {tempoTotal:F2}s ({tempoTotal / 60:F1} min)");
                    writer.WriteLine($"Tempo Mínimo:                 {tempoMin:F2}s");
                    writer.WriteLine($"Tempo Máximo:                 {tempoMax:F2}s");
                    writer.WriteLine();
                }

                // Features que mais falharam
                writer.WriteLine("─────────────────────────────────────────────────────");
                writer.WriteLine("FEATURES QUE MAIS FALHARAM");
                writer.WriteLine("─────────────────────────────────────────────────────");

                var todasFeatures = resultados
                    .SelectMany(r => r.Features)
                    .GroupBy(f => f.Key)
                    .Select(g => new
                    {
                        Feature = g.Key,
                        TotalFalhas = g.Count(f => f.Value == 0),
                        TotalAvaliadas = g.Count(f => f.Value != -1),
                        PercentualFalha = g.Count(f => f.Value != -1) > 0
                            ? (g.Count(f => f.Value == 0) * 100.0 / g.Count(f => f.Value != -1))
                            : 0
                    })
                    .OrderByDescending(f => f.TotalFalhas)
                    .ToList();

                foreach (var feature in todasFeatures)
                {
                    writer.WriteLine($"{feature.Feature,-30} : {feature.TotalFalhas,4} falhas ({feature.PercentualFalha:F1}% de {feature.TotalAvaliadas} avaliadas)");
                }

                writer.WriteLine();
                writer.WriteLine("═══════════════════════════════════════════════════════");

                Console.WriteLine($"[CsvService] ✓ Resumo estatístico salvo: {caminhoArquivo}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERRO] Falha ao salvar resumo: {ex.Message}");
            }
        }
    }
}
