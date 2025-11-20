using System;
using System.Collections.Generic;
using System.Linq;

namespace BioGazeLocalTest.Models
{
    /// <summary>
    /// Representa o resultado completo da avaliação de qualidade de uma foto.
    /// Contém as 14 características avaliadas pelo BioGaze e métricas de resumo.
    /// </summary>
    public class ResultadoAvaliacao
    {
        /// <summary>
        /// Identificador único da foto (PID)
        /// </summary>
        public int PID { get; set; }

        /// <summary>
        /// Nome do arquivo avaliado
        /// </summary>
        public string NomeArquivo { get; set; } = string.Empty;

        /// <summary>
        /// Caminho completo do arquivo (útil para visualização)
        /// </summary>
        public string CaminhoArquivo { get; set; } = string.Empty;

        /// <summary>
        /// Dicionário com os valores das 14 features avaliadas.
        /// Chave: nome da feature (ex: "eyes_open")
        /// Valor: 1 = passou, 0 = falhou, -1 = não avaliado
        /// </summary>
        public Dictionary<string, int> Features { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Data e hora em que a avaliação foi realizada
        /// </summary>
        public DateTime DataAvaliacao { get; set; } = DateTime.Now;

        /// <summary>
        /// Tempo de processamento em segundos
        /// </summary>
        public double TempoProcessamento { get; set; }

        /// <summary>
        /// Indica se a foto foi aprovada em todas as features avaliadas.
        /// True = todas features avaliadas têm valor 1 (passou)
        /// False = pelo menos uma feature tem valor 0 (falhou) ou todas são -1
        /// </summary>
        public bool Aprovada
        {
            get
            {
                // Se não tem features avaliadas (todas -1), não está aprovada
                if (TotalFeaturesAvaliadas == 0)
                    return false;

                // Aprovada se todas as features avaliadas (que não são -1) têm valor 1
                return Features.All(f => f.Value == -1 || f.Value == 1);
            }
        }

        /// <summary>
        /// Lista de features que falharam (valor 0)
        /// </summary>
        public List<string> FeaturesFalharam
        {
            get
            {
                return Features
                    .Where(f => f.Value == 0)
                    .Select(f => f.Key)
                    .ToList();
            }
        }

        /// <summary>
        /// Motivo da rejeição (lista de features que falharam, separadas por vírgula)
        /// Retorna string vazia se aprovada
        /// </summary>
        public string MotivoRejeicao
        {
            get
            {
                if (Aprovada)
                    return string.Empty;

                var falharam = FeaturesFalharam;

                if (falharam.Count == 0)
                {
                    // Todas features são -1 (não avaliadas)
                    return "Nenhuma feature foi avaliada (provavelmente nenhum rosto detectado)";
                }

                return string.Join(", ", falharam);
            }
        }

        /// <summary>
        /// Total de features que foram avaliadas (valor diferente de -1)
        /// </summary>
        public int TotalFeaturesAvaliadas
        {
            get
            {
                return Features.Count(f => f.Value != -1);
            }
        }

        /// <summary>
        /// Total de features que passaram (valor = 1)
        /// </summary>
        public int TotalFeaturesAprovadas
        {
            get
            {
                return Features.Count(f => f.Value == 1);
            }
        }

        /// <summary>
        /// Construtor vazio
        /// </summary>
        public ResultadoAvaliacao()
        {
        }

        /// <summary>
        /// Construtor com parâmetros básicos
        /// </summary>
        public ResultadoAvaliacao(int pid, string nomeArquivo, string caminhoArquivo)
        {
            PID = pid;
            NomeArquivo = nomeArquivo;
            CaminhoArquivo = caminhoArquivo;
        }

        /// <summary>
        /// Obtém o valor de uma feature específica
        /// </summary>
        /// <param name="nomeFeature">Nome da feature</param>
        /// <returns>Valor da feature (1, 0, ou -1) ou -1 se não existir</returns>
        public int ObterValorFeature(string nomeFeature)
        {
            return Features.ContainsKey(nomeFeature) ? Features[nomeFeature] : -1;
        }

        /// <summary>
        /// Define o valor de uma feature
        /// </summary>
        /// <param name="nomeFeature">Nome da feature</param>
        /// <param name="valor">Valor (1, 0, ou -1)</param>
        public void DefinirValorFeature(string nomeFeature, int valor)
        {
            Features[nomeFeature] = valor;
        }

        /// <summary>
        /// Retorna um resumo legível do resultado
        /// </summary>
        public override string ToString()
        {
            string status = Aprovada ? "✅ APROVADA" : "❌ REJEITADA";
            string tempo = $"{TempoProcessamento:F2}s";
            string resumo = $"{TotalFeaturesAprovadas}/{TotalFeaturesAvaliadas} features aprovadas";

            return $"PID {PID} - {NomeArquivo}: {status} ({resumo}, tempo: {tempo})";
        }

        /// <summary>
        /// Retorna um resumo detalhado em múltiplas linhas
        /// </summary>
        public string ToStringDetalhado()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"═══════════════════════════════════════════");
            sb.AppendLine($"PID: {PID}");
            sb.AppendLine($"Arquivo: {NomeArquivo}");
            sb.AppendLine($"Status: {(Aprovada ? "✅ APROVADA" : "❌ REJEITADA")}");
            sb.AppendLine($"Tempo de Processamento: {TempoProcessamento:F2}s");
            sb.AppendLine($"Features Aprovadas: {TotalFeaturesAprovadas}/{TotalFeaturesAvaliadas}");

            if (!Aprovada && FeaturesFalharam.Count > 0)
            {
                sb.AppendLine($"Motivo da Rejeição: {MotivoRejeicao}");
            }

            sb.AppendLine($"─────────────────────────────────────────");
            sb.AppendLine("Features Detalhadas:");

            foreach (var feature in Features.OrderBy(f => f.Key))
            {
                string simbolo = feature.Value switch
                {
                    1 => "✓",
                    0 => "✗",
                    -1 => "?",
                    _ => "?"
                };

                string status = feature.Value switch
                {
                    1 => "PASSOU",
                    0 => "FALHOU",
                    -1 => "NÃO AVALIADO",
                    _ => "DESCONHECIDO"
                };

                sb.AppendLine($"  {simbolo} {feature.Key,-30} : {status}");
            }

            sb.AppendLine($"═══════════════════════════════════════════");

            return sb.ToString();
        }
    }
}
