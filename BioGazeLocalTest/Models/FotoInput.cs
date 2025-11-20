using System;

namespace BioGazeLocalTest.Models
{
    /// <summary>
    /// Representa uma foto de entrada para ser avaliada.
    /// Esta classe simula o que viria do banco de dados em produção.
    /// </summary>
    public class FotoInput
    {
        /// <summary>
        /// Identificador único da foto (PID)
        /// Em produção, isso virá do banco de dados.
        /// No teste local, pode ser gerado sequencialmente ou usar o nome do arquivo.
        /// </summary>
        public int PID { get; set; }

        /// <summary>
        /// Caminho completo para o arquivo de imagem no sistema de arquivos
        /// Exemplo: "C:\BioGaze_Testes\input\fotos_teste\foto001.jpg"
        /// </summary>
        public string CaminhoArquivo { get; set; } = string.Empty;

        /// <summary>
        /// Nome do arquivo (sem o caminho)
        /// Exemplo: "foto001.jpg"
        /// </summary>
        public string NomeArquivo => Path.GetFileName(CaminhoArquivo);

        /// <summary>
        /// Data/hora em que a foto foi "carregada" (simulação)
        /// Em produção, isso viria do banco de dados
        /// </summary>
        public DateTime DataUpload { get; set; } = DateTime.Now;

        /// <summary>
        /// Construtor vazio para inicialização
        /// </summary>
        public FotoInput()
        {
        }

        /// <summary>
        /// Construtor com parâmetros para facilitar criação
        /// </summary>
        /// <param name="pid">Identificador único</param>
        /// <param name="caminhoArquivo">Caminho completo do arquivo</param>
        public FotoInput(int pid, string caminhoArquivo)
        {
            PID = pid;
            CaminhoArquivo = caminhoArquivo;
        }

        /// <summary>
        /// Verifica se o arquivo existe no sistema de arquivos
        /// </summary>
        /// <returns>True se o arquivo existe, False caso contrário</returns>
        public bool ArquivoExiste()
        {
            return File.Exists(CaminhoArquivo);
        }

        /// <summary>
        /// Retorna representação em string para debug
        /// </summary>
        public override string ToString()
        {
            return $"PID: {PID}, Arquivo: {NomeArquivo}";
        }
    }
}
