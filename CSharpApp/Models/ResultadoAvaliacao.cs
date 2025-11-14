using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaliacaoQualidade.ConsoleApp.Models
{
    /// <summary>
    /// Representa o resultado da avaliação de qualidade de uma imagem
    /// </summary>
    public class ResultadoAvaliacao
    {
        /// <summary>
        /// Nome do arquivo da imagem avaliada
        /// </summary>
        public string NomeArquivo { get; set; }

        /// <summary>
        /// Dicionário com os resultados de cada feature
        /// Chave: nome da feature
        /// Valor: 1 = passou, 0 = falhou, -1 = não avaliado
        /// </summary>
        public Dictionary<string, int> Features { get; set; }

        /// <summary>
        /// Indica se a imagem foi aprovada (todas features == 1)
        /// </summary>
        public bool Aprovada
        {
            get
            {
                if (Features == null || !Features.Any())
                    return false;

                // Considera apenas features que foram avaliadas (valor != -1)
                var featuresAvaliadas = Features.Where(f => f.Value != -1);

                if (!featuresAvaliadas.Any())
                    return false;

                // Aprovada se todas as features avaliadas == 1
                return featuresAvaliadas.All(f => f.Value == 1);
            }
        }

        /// <summary>
        /// Retorna lista de features que falharam (valor == 0)
        /// </summary>
        public string MotivoRejeicao
        {
            get
            {
                if (Features == null)
                    return string.Empty;

                var featuresFalharam = Features
                    .Where(f => f.Value == 0)
                    .Select(f => f.Key)
                    .ToList();

                return featuresFalharam.Any()
                    ? string.Join(", ", featuresFalharam)
                    : string.Empty;
            }
        }

        /// <summary>
        /// Total de features avaliadas (valor != -1)
        /// </summary>
        public int TotalFeaturesAvaliadas
        {
            get
            {
                if (Features == null)
                    return 0;

                return Features.Count(f => f.Value != -1);
            }
        }

        /// <summary>
        /// Total de features aprovadas (valor == 1)
        /// </summary>
        public int TotalFeaturesAprovadas
        {
            get
            {
                if (Features == null)
                    return 0;

                return Features.Count(f => f.Value == 1);
            }
        }

        public ResultadoAvaliacao()
        {
            Features = new Dictionary<string, int>();
        }

        public ResultadoAvaliacao(string nomeArquivo) : this()
        {
            NomeArquivo = nomeArquivo;
        }

        /// <summary>
        /// Retorna representação em string do resultado
        /// </summary>
        public override string ToString()
        {
            var status = Aprovada ? "APROVADA" : "REJEITADA";
            var info = $"{NomeArquivo}: {status} ({TotalFeaturesAprovadas}/{TotalFeaturesAvaliadas} features)";

            if (!Aprovada && !string.IsNullOrEmpty(MotivoRejeicao))
            {
                info += $" - Falhas: {MotivoRejeicao}";
            }

            return info;
        }

        /// <summary>
        /// Obtém o valor de uma feature específica
        /// </summary>
        /// <param name="nomeFeature">Nome da feature</param>
        /// <returns>Valor da feature (1, 0 ou -1)</returns>
        public int ObterValorFeature(string nomeFeature)
        {
            if (Features == null || !Features.ContainsKey(nomeFeature))
                return -1;

            return Features[nomeFeature];
        }

        /// <summary>
        /// Define o valor de uma feature
        /// </summary>
        /// <param name="nomeFeature">Nome da feature</param>
        /// <param name="valor">Valor (1, 0 ou -1)</param>
        public void DefinirValorFeature(string nomeFeature, int valor)
        {
            if (Features == null)
                Features = new Dictionary<string, int>();

            Features[nomeFeature] = valor;
        }
    }
}
