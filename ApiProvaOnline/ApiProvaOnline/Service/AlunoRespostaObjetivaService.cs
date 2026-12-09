using System.Security.Cryptography.X509Certificates;
using ApiProvaOnline.Model;
using MySql.Data.MySqlClient;

namespace ApiProvaOnline.Service
{
    public class AlunoRespostaObjetivaService
    {

        public void CadastrarAlunoRespostaObjetiva(AlunoRespostaObjetiva AlunoRespostaObjetiva)
        {
            string sql = "insert into alunorespostaobjetiva (idAluno, IdPerguntaObjetiva, Resposta, PontuacaoFinal, DataHoraRegistro) VALUES (@idAluno, @idPerguntaObjetiva, @resposta, @pontuacaoFinal, @dataHoraRegistro)";

            // GetConnection() já devolve a conexão aberta; abrir de novo lança exceção.
            MySqlConnection connection = DbConnection.GetConnection();

            try
            {
                MySqlCommand command = new MySqlCommand(sql, connection);
                command.Parameters.AddWithValue("@idAluno", AlunoRespostaObjetiva.IdAluno);
                command.Parameters.AddWithValue("@idPerguntaObjetiva", AlunoRespostaObjetiva.IdPerguntaObjetiva);
                command.Parameters.AddWithValue("@resposta", AlunoRespostaObjetiva.Resposta.ToString());
                command.Parameters.AddWithValue("@pontuacaoFinal", AlunoRespostaObjetiva.PontuacaoFinal);
                command.Parameters.AddWithValue("@dataHoraRegistro", AlunoRespostaObjetiva.DataHorRegistro);

                command.ExecuteNonQuery();
            }
            catch (Exception)
            {

                throw;
            }
            finally
            { 
            
                connection.Close();
                
            }
        }
        public bool RemoverAlunoRespostaObjetiva(int id)
        {
            string sql = $"delete * from alunorespostaobjetiva where id = {id}";

            MySqlConnection connection = DbConnection.GetConnection();

            try
            {
                MySqlCommand command = new MySqlCommand(sql , connection);
                
                int LinhasAfetadas = command.ExecuteNonQuery();

                if (LinhasAfetadas > 0)
                {
                    return true;

                }
                else
                {
                    return false;
                
                }

            }
            catch (Exception)
            {

                throw;
            }
            finally
            {

                connection.Close();

            }
        }
        public AlunoRespostaObjetiva BuscarAlunoRespostaObjetiva(int id)
        {
            string sql = $"select * from AlunoRespostaObjetiva where id = {id}";
            
            MySqlConnection connection = DbConnection.GetConnection();

            try
            {
                
                MySqlCommand command = new MySqlCommand(sql, connection);

                MySqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {

                    AlunoRespostaObjetiva alunoRespostaObjetiva = new AlunoRespostaObjetiva();
                    {
                        alunoRespostaObjetiva.Id = reader.GetInt32("id");
                        alunoRespostaObjetiva.IdPerguntaObjetiva = reader.GetInt32("idPerguntaObjetiva");
                        alunoRespostaObjetiva.DataHorRegistro = reader.GetDateTime("DataHoraRegistro");
                        alunoRespostaObjetiva.PontuacaoFinal = reader.GetChar("PontuacaoFinal");
                        alunoRespostaObjetiva.IdAluno = reader.GetInt32("IdAluno");
                        alunoRespostaObjetiva.Resposta = reader.GetChar("Resposta");

                        return alunoRespostaObjetiva;

                    }

                
                }
                

            }
            catch (Exception)
            {

                throw;
            }
            finally
            { 
                
                connection.Close(); 
            
            
            }
            return null;

        }

        public bool AtualizarAlunoRespostaObjetiva(AlunoRespostaObjetiva alunoRespostaObjetiva)
        {
            string sql = "update AlunoRespostaObjetiva set IdAluno = @idAluno, IdPerguntaObjetiva = @idPerguntaObjetiva, Resposta = @resposta, PontuacaoFinal = @pontuacaoFinal, DataHoraRegistro = @dataHoraRegistro where Id = @id";

            MySqlConnection connection = DbConnection.GetConnection();

            try
            {

                MySqlCommand command = new MySqlCommand(sql, connection);
                command.Parameters.AddWithValue("@idAluno", alunoRespostaObjetiva.IdAluno);
                command.Parameters.AddWithValue("@idPerguntaObjetiva", alunoRespostaObjetiva.IdPerguntaObjetiva);
                command.Parameters.AddWithValue("@resposta", alunoRespostaObjetiva.Resposta.ToString());
                command.Parameters.AddWithValue("@pontuacaoFinal", alunoRespostaObjetiva.PontuacaoFinal);
                command.Parameters.AddWithValue("@dataHoraRegistro", alunoRespostaObjetiva.DataHorRegistro);
                command.Parameters.AddWithValue("@id", alunoRespostaObjetiva.Id);

                int LinhasAfetadas = command.ExecuteNonQuery();

                if (LinhasAfetadas > 0)
                {
                    return true;
                }
                else
                {
                    return false;
                }

            }
            catch (Exception)
            {

                throw;
            }
            finally
            {
                connection.Close();
            }
        }

    }
}
