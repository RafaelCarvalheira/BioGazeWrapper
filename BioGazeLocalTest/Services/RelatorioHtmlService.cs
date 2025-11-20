using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BioGazeLocalTest.Models;

namespace BioGazeLocalTest.Services
{
    /// <summary>
    /// Serviço responsável por gerar relatório HTML interativo.
    /// O relatório permite visualizar as fotos lado a lado com seus resultados.
    ///
    /// Funcionalidades do HTML gerado:
    /// - Estatísticas gerais no topo
    /// - Cards para cada foto mostrando imagem + resultados
    /// - Cores diferentes para aprovadas (verde) e rejeitadas (vermelho)
    /// - Features coloridas (verde=passou, vermelho=falhou, laranja=não avaliado)
    /// - Pode ser aberto em qualquer navegador
    /// </summary>
    public class RelatorioHtmlService
    {
        /// <summary>
        /// Gera o relatório HTML completo.
        /// </summary>
        /// <param name="caminhoArquivo">Caminho onde salvar o HTML</param>
        /// <param name="resultados">Lista de resultados da avaliação</param>
        public void GerarRelatorio(string caminhoArquivo, List<ResultadoAvaliacao> resultados)
        {
            Console.WriteLine($"\n[RelatorioHtml] Gerando relatório HTML...");
            Console.WriteLine($"[RelatorioHtml] Arquivo: {caminhoArquivo}");

            try
            {
                // Cria pasta se não existir
                var diretorio = Path.GetDirectoryName(caminhoArquivo);
                if (!string.IsNullOrEmpty(diretorio) && !Directory.Exists(diretorio))
                {
                    Directory.CreateDirectory(diretorio);
                }

                // Gera o HTML
                var html = GerarHtmlCompleto(resultados);

                // Salva arquivo
                File.WriteAllText(caminhoArquivo, html, Encoding.UTF8);

                Console.WriteLine($"[RelatorioHtml] ✓ Relatório HTML gerado com sucesso!");
                Console.WriteLine($"[RelatorioHtml] Abra em um navegador para visualizar");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERRO] Falha ao gerar HTML: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Gera o HTML completo com estrutura, estilos e conteúdo.
        /// </summary>
        private string GerarHtmlCompleto(List<ResultadoAvaliacao> resultados)
        {
            var sb = new StringBuilder();

            // Cabeçalho HTML e estilos CSS
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"pt-BR\">");
            sb.AppendLine("<head>");
            sb.AppendLine("    <meta charset=\"UTF-8\">");
            sb.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
            sb.AppendLine("    <title>BioGaze - Relatório de Avaliação</title>");
            sb.AppendLine(GerarEstilosCSS());
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine("    <div class=\"container\">");

            // Título
            sb.AppendLine("        <h1>📊 Relatório de Avaliação BioGaze</h1>");
            sb.AppendLine($"        <p class=\"data-relatorio\">Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm:ss}</p>");

            // Estatísticas gerais
            sb.AppendLine(GerarEstatisticasGerais(resultados));

            // Filtros (botões para mostrar apenas aprovadas ou rejeitadas)
            sb.AppendLine(GerarFiltros());

            // Cards de fotos
            sb.AppendLine("        <div class=\"fotos-container\" id=\"fotosContainer\">");

            foreach (var resultado in resultados)
            {
                sb.AppendLine(GerarCardFoto(resultado));
            }

            sb.AppendLine("        </div>"); // fecha fotos-container

            // JavaScript para filtros
            sb.AppendLine(GerarJavaScript());

            sb.AppendLine("    </div>"); // fecha container
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }

        /// <summary>
        /// Gera os estilos CSS do relatório.
        /// </summary>
        private string GerarEstilosCSS()
        {
            return @"
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }

        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            padding: 20px;
        }

        .container {
            max-width: 1400px;
            margin: 0 auto;
            background: white;
            border-radius: 16px;
            padding: 40px;
            box-shadow: 0 20px 60px rgba(0,0,0,0.3);
        }

        h1 {
            color: #2d3748;
            text-align: center;
            margin-bottom: 10px;
            font-size: 2.5em;
        }

        .data-relatorio {
            text-align: center;
            color: #718096;
            margin-bottom: 30px;
        }

        /* Estatísticas Gerais */
        .stats {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 30px;
            border-radius: 12px;
            margin-bottom: 30px;
            box-shadow: 0 4px 6px rgba(0,0,0,0.1);
        }

        .stats h2 {
            margin-bottom: 20px;
            font-size: 1.8em;
        }

        .stats-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 20px;
        }

        .stat-item {
            background: rgba(255,255,255,0.2);
            padding: 15px;
            border-radius: 8px;
        }

        .stat-label {
            font-size: 0.9em;
            opacity: 0.9;
            margin-bottom: 5px;
        }

        .stat-value {
            font-size: 2em;
            font-weight: bold;
        }

        /* Filtros */
        .filtros {
            display: flex;
            justify-content: center;
            gap: 15px;
            margin-bottom: 30px;
        }

        .btn-filtro {
            padding: 12px 30px;
            border: none;
            border-radius: 8px;
            font-size: 1em;
            font-weight: 600;
            cursor: pointer;
            transition: all 0.3s ease;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
        }

        .btn-filtro:hover {
            transform: translateY(-2px);
            box-shadow: 0 4px 8px rgba(0,0,0,0.2);
        }

        .btn-todas { background: #4299e1; color: white; }
        .btn-aprovadas { background: #48bb78; color: white; }
        .btn-rejeitadas { background: #f56565; color: white; }
        .btn-filtro.active { box-shadow: 0 0 0 3px rgba(66, 153, 225, 0.5); }

        /* Container de Fotos */
        .fotos-container {
            display: flex;
            flex-direction: column;
            gap: 30px;
        }

        /* Card de Foto */
        .foto-card {
            background: white;
            border-radius: 12px;
            padding: 25px;
            box-shadow: 0 4px 6px rgba(0,0,0,0.1);
            display: flex;
            gap: 30px;
            transition: all 0.3s ease;
        }

        .foto-card:hover {
            box-shadow: 0 8px 16px rgba(0,0,0,0.2);
        }

        .foto-card.aprovada {
            border-left: 6px solid #48bb78;
        }

        .foto-card.rejeitada {
            border-left: 6px solid #f56565;
        }

        .foto-card.hidden {
            display: none;
        }

        /* Imagem */
        .foto-img-container {
            flex-shrink: 0;
        }

        .foto-img {
            width: 300px;
            height: 400px;
            object-fit: contain;
            border: 2px solid #e2e8f0;
            border-radius: 8px;
            background: #f7fafc;
        }

        /* Detalhes */
        .foto-detalhes {
            flex: 1;
        }

        .foto-header {
            margin-bottom: 20px;
        }

        .foto-header h3 {
            color: #2d3748;
            margin-bottom: 10px;
            font-size: 1.5em;
        }

        .foto-status {
            display: inline-block;
            padding: 8px 16px;
            border-radius: 20px;
            font-weight: 600;
            font-size: 1em;
            margin-bottom: 10px;
        }

        .status-aprovada {
            background: #c6f6d5;
            color: #22543d;
        }

        .status-rejeitada {
            background: #fed7d7;
            color: #742a2a;
        }

        .foto-info {
            color: #4a5568;
            margin-bottom: 20px;
        }

        .foto-info p {
            margin: 5px 0;
        }

        /* Features */
        .features-titulo {
            color: #2d3748;
            margin-bottom: 15px;
            font-size: 1.2em;
        }

        .features-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
            gap: 10px;
        }

        .feature-item {
            padding: 10px 15px;
            border-radius: 6px;
            font-size: 0.95em;
            display: flex;
            align-items: center;
            gap: 10px;
        }

        .feature-passou {
            background: #c6f6d5;
            color: #22543d;
        }

        .feature-falhou {
            background: #fed7d7;
            color: #742a2a;
        }

        .feature-nao-avaliado {
            background: #feebc8;
            color: #7c2d12;
        }

        .feature-icon {
            font-weight: bold;
            font-size: 1.2em;
        }

        /* Responsivo */
        @media (max-width: 768px) {
            .foto-card {
                flex-direction: column;
            }

            .foto-img {
                width: 100%;
                height: auto;
            }

            .stats-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>";
        }

        /// <summary>
        /// Gera a seção de estatísticas gerais.
        /// </summary>
        private string GerarEstatisticasGerais(List<ResultadoAvaliacao> resultados)
        {
            int total = resultados.Count;
            int aprovadas = resultados.Count(r => r.Aprovada);
            int rejeitadas = total - aprovadas;
            double percentualAprovadas = total > 0 ? (aprovadas * 100.0 / total) : 0;
            double tempoMedio = resultados.Count > 0 ? resultados.Average(r => r.TempoProcessamento) : 0;
            double tempoTotal = resultados.Sum(r => r.TempoProcessamento);

            var sb = new StringBuilder();
            sb.AppendLine("        <div class=\"stats\">");
            sb.AppendLine("            <h2>📈 Estatísticas Gerais</h2>");
            sb.AppendLine("            <div class=\"stats-grid\">");

            sb.AppendLine("                <div class=\"stat-item\">");
            sb.AppendLine("                    <div class=\"stat-label\">Total de Fotos</div>");
            sb.AppendLine($"                    <div class=\"stat-value\">{total}</div>");
            sb.AppendLine("                </div>");

            sb.AppendLine("                <div class=\"stat-item\">");
            sb.AppendLine("                    <div class=\"stat-label\">Aprovadas</div>");
            sb.AppendLine($"                    <div class=\"stat-value\">{aprovadas} ({percentualAprovadas:F1}%)</div>");
            sb.AppendLine("                </div>");

            sb.AppendLine("                <div class=\"stat-item\">");
            sb.AppendLine("                    <div class=\"stat-label\">Rejeitadas</div>");
            sb.AppendLine($"                    <div class=\"stat-value\">{rejeitadas}</div>");
            sb.AppendLine("                </div>");

            sb.AppendLine("                <div class=\"stat-item\">");
            sb.AppendLine("                    <div class=\"stat-label\">Tempo Médio</div>");
            sb.AppendLine($"                    <div class=\"stat-value\">{tempoMedio:F2}s</div>");
            sb.AppendLine("                </div>");

            sb.AppendLine("                <div class=\"stat-item\">");
            sb.AppendLine("                    <div class=\"stat-label\">Tempo Total</div>");
            sb.AppendLine($"                    <div class=\"stat-value\">{tempoTotal / 60:F1} min</div>");
            sb.AppendLine("                </div>");

            sb.AppendLine("            </div>");
            sb.AppendLine("        </div>");

            return sb.ToString();
        }

        /// <summary>
        /// Gera os botões de filtro.
        /// </summary>
        private string GerarFiltros()
        {
            return @"
        <div class=""filtros"">
            <button class=""btn-filtro btn-todas active"" onclick=""filtrar('todas')"">Todas</button>
            <button class=""btn-filtro btn-aprovadas"" onclick=""filtrar('aprovadas')"">Aprovadas</button>
            <button class=""btn-filtro btn-rejeitadas"" onclick=""filtrar('rejeitadas')"">Rejeitadas</button>
        </div>";
        }

        /// <summary>
        /// Gera o card HTML de uma foto.
        /// </summary>
        private string GerarCardFoto(ResultadoAvaliacao resultado)
        {
            var sb = new StringBuilder();

            string classeFoto = resultado.Aprovada ? "aprovada" : "rejeitada";
            string classeStatus = resultado.Aprovada ? "status-aprovada" : "status-rejeitada";
            string textoStatus = resultado.Aprovada ? "✅ APROVADA" : "❌ REJEITADA";

            sb.AppendLine($"            <div class=\"foto-card {classeFoto}\" data-status=\"{classeFoto}\">");

            // Imagem
            sb.AppendLine("                <div class=\"foto-img-container\">");
            // Usa file:/// para abrir imagem local no navegador
            string caminhoImg = "file:///" + resultado.CaminhoArquivo.Replace("\\", "/");
            sb.AppendLine($"                    <img src=\"{caminhoImg}\" class=\"foto-img\" alt=\"{resultado.NomeArquivo}\" />");
            sb.AppendLine("                </div>");

            // Detalhes
            sb.AppendLine("                <div class=\"foto-detalhes\">");
            sb.AppendLine("                    <div class=\"foto-header\">");
            sb.AppendLine($"                        <h3>PID: {resultado.PID} - {resultado.NomeArquivo}</h3>");
            sb.AppendLine($"                        <span class=\"foto-status {classeStatus}\">{textoStatus}</span>");
            sb.AppendLine("                    </div>");

            sb.AppendLine("                    <div class=\"foto-info\">");
            sb.AppendLine($"                        <p><strong>Tempo de Processamento:</strong> {resultado.TempoProcessamento:F2}s</p>");
            sb.AppendLine($"                        <p><strong>Features Aprovadas:</strong> {resultado.TotalFeaturesAprovadas}/{resultado.TotalFeaturesAvaliadas}</p>");

            if (!resultado.Aprovada && !string.IsNullOrEmpty(resultado.MotivoRejeicao))
            {
                sb.AppendLine($"                        <p><strong>Motivo da Rejeição:</strong> {resultado.MotivoRejeicao}</p>");
            }

            sb.AppendLine("                    </div>");

            // Features
            sb.AppendLine("                    <h4 class=\"features-titulo\">Features Avaliadas:</h4>");
            sb.AppendLine("                    <div class=\"features-grid\">");

            foreach (var feature in resultado.Features.OrderBy(f => f.Key))
            {
                string classeFeature = feature.Value switch
                {
                    1 => "feature-passou",
                    0 => "feature-falhou",
                    -1 => "feature-nao-avaliado",
                    _ => "feature-nao-avaliado"
                };

                string icone = feature.Value switch
                {
                    1 => "✓",
                    0 => "✗",
                    -1 => "?",
                    _ => "?"
                };

                sb.AppendLine($"                        <div class=\"feature-item {classeFeature}\">");
                sb.AppendLine($"                            <span class=\"feature-icon\">{icone}</span>");
                sb.AppendLine($"                            <span>{feature.Key}</span>");
                sb.AppendLine("                        </div>");
            }

            sb.AppendLine("                    </div>");
            sb.AppendLine("                </div>");
            sb.AppendLine("            </div>");

            return sb.ToString();
        }

        /// <summary>
        /// Gera o JavaScript para os filtros funcionarem.
        /// </summary>
        private string GerarJavaScript()
        {
            return @"
    <script>
        function filtrar(tipo) {
            // Atualiza botões ativos
            document.querySelectorAll('.btn-filtro').forEach(btn => {
                btn.classList.remove('active');
            });

            if (tipo === 'todas') {
                document.querySelector('.btn-todas').classList.add('active');
            } else if (tipo === 'aprovadas') {
                document.querySelector('.btn-aprovadas').classList.add('active');
            } else if (tipo === 'rejeitadas') {
                document.querySelector('.btn-rejeitadas').classList.add('active');
            }

            // Filtra cards
            document.querySelectorAll('.foto-card').forEach(card => {
                if (tipo === 'todas') {
                    card.classList.remove('hidden');
                } else {
                    const status = card.getAttribute('data-status');
                    if (status === tipo.slice(0, -1)) { // remove 's' do plural
                        card.classList.remove('hidden');
                    } else {
                        card.classList.add('hidden');
                    }
                }
            });
        }
    </script>";
        }
    }
}
