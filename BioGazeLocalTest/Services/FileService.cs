using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BioGazeLocalTest.Models;

namespace BioGazeLocalTest.Services
{
    /// <summary>
    /// Serviço responsável por buscar e gerenciar arquivos de imagem.
    /// Funcionalidades:
    /// - Buscar todas as imagens em uma pasta
    /// - Validar se arquivos são imagens válidas
    /// - Gerar objetos FotoInput a partir dos arquivos encontrados
    /// </summary>
    public class FileService
    {
        /// <summary>
        /// Extensões de arquivo suportadas (imagens)
        /// </summary>
        private readonly string[] _extensoesValidas = { ".jpg", ".jpeg", ".png", ".bmp" };

        /// <summary>
        /// Busca todas as fotos em uma pasta especificada.
        /// Procura recursivamente em subpastas também.
        /// </summary>
        /// <param name="pastaInput">Caminho completo da pasta a ser varrida</param>
        /// <param name="recursivo">Se true, busca em subpastas também</param>
        /// <returns>Lista de objetos FotoInput com as fotos encontradas</returns>
        public List<FotoInput> BuscarFotos(string pastaInput, bool recursivo = false)
        {
            Console.WriteLine($"\n[FileService] Buscando fotos em: {pastaInput}");
            Console.WriteLine($"[FileService] Busca recursiva: {(recursivo ? "Sim" : "Não")}");

            // Validação: verifica se a pasta existe
            if (!Directory.Exists(pastaInput))
            {
                throw new DirectoryNotFoundException($"Pasta não encontrada: {pastaInput}");
            }

            // Busca arquivos
            var opcaoBusca = recursivo ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var todosArquivos = Directory.GetFiles(pastaInput, "*.*", opcaoBusca);

            Console.WriteLine($"[FileService] Total de arquivos encontrados: {todosArquivos.Length}");

            // Filtra apenas arquivos de imagem válidos
            var arquivosImagem = todosArquivos
                .Where(arquivo => EhImagemValida(arquivo))
                .OrderBy(arquivo => arquivo) // Ordena alfabeticamente
                .ToList();

            Console.WriteLine($"[FileService] Arquivos de imagem válidos: {arquivosImagem.Count}");

            // Converte para objetos FotoInput
            var fotos = new List<FotoInput>();
            int pid = 1; // PID começa em 1 e incrementa

            foreach (var arquivo in arquivosImagem)
            {
                var foto = new FotoInput
                {
                    PID = pid++,
                    CaminhoArquivo = arquivo,
                    DataUpload = File.GetCreationTime(arquivo) // Usa data de criação do arquivo
                };

                fotos.Add(foto);
            }

            Console.WriteLine($"[FileService] Total de fotos carregadas: {fotos.Count}\n");

            return fotos;
        }

        /// <summary>
        /// Verifica se um arquivo é uma imagem válida baseado na extensão.
        /// </summary>
        /// <param name="caminhoArquivo">Caminho do arquivo</param>
        /// <returns>True se for uma imagem válida, False caso contrário</returns>
        public bool EhImagemValida(string caminhoArquivo)
        {
            try
            {
                var extensao = Path.GetExtension(caminhoArquivo).ToLower();
                return _extensoesValidas.Contains(extensao);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Obtém informações sobre os tipos de arquivo em uma pasta.
        /// Útil para debug e estatísticas.
        /// </summary>
        /// <param name="pastaInput">Caminho da pasta</param>
        /// <returns>Dicionário com extensão e contagem</returns>
        public Dictionary<string, int> ObterEstatisticasArquivos(string pastaInput)
        {
            if (!Directory.Exists(pastaInput))
            {
                throw new DirectoryNotFoundException($"Pasta não encontrada: {pastaInput}");
            }

            var arquivos = Directory.GetFiles(pastaInput, "*.*", SearchOption.AllDirectories);

            var estatisticas = arquivos
                .GroupBy(arquivo => Path.GetExtension(arquivo).ToLower())
                .ToDictionary(
                    grupo => string.IsNullOrEmpty(grupo.Key) ? "(sem extensão)" : grupo.Key,
                    grupo => grupo.Count()
                );

            return estatisticas;
        }

        /// <summary>
        /// Cria uma pasta se ela não existir.
        /// Útil para criar pastas de output.
        /// </summary>
        /// <param name="caminhoPasta">Caminho completo da pasta</param>
        public void CriarPastaSeNaoExistir(string caminhoPasta)
        {
            if (!Directory.Exists(caminhoPasta))
            {
                Directory.CreateDirectory(caminhoPasta);
                Console.WriteLine($"[FileService] Pasta criada: {caminhoPasta}");
            }
        }

        /// <summary>
        /// Copia um arquivo para outra pasta.
        /// Usado para organizar fotos aprovadas/rejeitadas.
        /// </summary>
        /// <param name="arquivoOrigem">Caminho do arquivo origem</param>
        /// <param name="pastaDestino">Pasta de destino</param>
        /// <param name="sobrescrever">Se true, sobrescreve arquivo existente</param>
        /// <returns>Caminho completo do arquivo copiado</returns>
        public string CopiarArquivo(string arquivoOrigem, string pastaDestino, bool sobrescrever = true)
        {
            if (!File.Exists(arquivoOrigem))
            {
                throw new FileNotFoundException($"Arquivo não encontrado: {arquivoOrigem}");
            }

            // Cria pasta de destino se não existir
            CriarPastaSeNaoExistir(pastaDestino);

            // Monta caminho completo do destino
            var nomeArquivo = Path.GetFileName(arquivoOrigem);
            var caminhoDestino = Path.Combine(pastaDestino, nomeArquivo);

            // Copia arquivo
            File.Copy(arquivoOrigem, caminhoDestino, sobrescrever);

            return caminhoDestino;
        }

        /// <summary>
        /// Organiza fotos por resultado (aprovadas/rejeitadas).
        /// Copia os arquivos para pastas separadas.
        /// </summary>
        /// <param name="resultados">Lista de resultados</param>
        /// <param name="pastaBase">Pasta base onde criar subpastas</param>
        public void OrganizarFotosPorResultado(List<ResultadoAvaliacao> resultados, string pastaBase)
        {
            Console.WriteLine($"\n[FileService] Organizando fotos por resultado...");

            // Cria pastas
            var pastaAprovadas = Path.Combine(pastaBase, "aprovadas");
            var pastaRejeitadas = Path.Combine(pastaBase, "rejeitadas");

            CriarPastaSeNaoExistir(pastaAprovadas);
            CriarPastaSeNaoExistir(pastaRejeitadas);

            int aprovadas = 0;
            int rejeitadas = 0;

            foreach (var resultado in resultados)
            {
                try
                {
                    if (resultado.Aprovada)
                    {
                        CopiarArquivo(resultado.CaminhoArquivo, pastaAprovadas);
                        aprovadas++;
                    }
                    else
                    {
                        // Para rejeitadas, cria subpastas por motivo
                        if (resultado.FeaturesFalharam.Count > 0)
                        {
                            // Cria pasta para cada feature que falhou
                            foreach (var feature in resultado.FeaturesFalharam)
                            {
                                var pastaFeature = Path.Combine(pastaRejeitadas, feature);
                                CopiarArquivo(resultado.CaminhoArquivo, pastaFeature);
                            }
                        }
                        else
                        {
                            // Se não tem features que falharam (todas -1), coloca em pasta genérica
                            var pastaNaoAvaliada = Path.Combine(pastaRejeitadas, "nao_avaliadas");
                            CopiarArquivo(resultado.CaminhoArquivo, pastaNaoAvaliada);
                        }
                        rejeitadas++;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERRO] Falha ao copiar {resultado.NomeArquivo}: {ex.Message}");
                }
            }

            Console.WriteLine($"[FileService] Fotos organizadas:");
            Console.WriteLine($"  - Aprovadas: {aprovadas} → {pastaAprovadas}");
            Console.WriteLine($"  - Rejeitadas: {rejeitadas} → {pastaRejeitadas}");
        }
    }
}
