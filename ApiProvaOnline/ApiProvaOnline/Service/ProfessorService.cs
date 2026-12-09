using System.Data;
using System.Security.Cryptography.X509Certificates;
using ApiProvaOnline.Model;
using MySql.Data.MySqlClient;

namespace ApiProvaOnline.Service
{
    public class ProfessorService
    {
        public void CadastrarProfessor(Professor professor)
        {
            string sql = $"insert into Professor (Nome, Email, Senha, DataHoraRegistro) VALUES ('{professor.Nome}', '{professor.Email}','{professor.Senha}', '{professor.DataHoraRegistro.ToString("yyyy-MM-dd HH:mm:ss")}')";



            MySqlConnection connection = DbConnection.GetConnection();



            try
            {
                MySqlCommand command = new MySqlCommand(sql, connection);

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
        public bool RemoverProfessor(int Id)
        {
            string sql = $"delete from Professor where Id = '{Id}'";

            MySqlConnection connection = DbConnection.GetConnection();


            try
            {

                MySqlCommand command = new MySqlCommand(sql, connection);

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
        public Professor BuscarProfessor(int Id)
        {

            string sql = $"select * from Professor where Id = '{Id}'";

            MySqlConnection connection = DbConnection.GetConnection();

            try
            {

                MySqlCommand command = new MySqlCommand(sql, connection);

                MySqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    Professor professor = new Professor();

                    {
                        professor.Id = reader.GetInt32("id");
                        professor.Nome = reader.GetString("Nome");
                        professor.Email = reader.GetString("Email");
                        professor.DataHoraRegistro = reader.GetDateTime("DataHoraRegistro");


                    }

                    return professor;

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

        public List<Professor> ListarProfessores()
        {
            string sql = "select * from Professor order by Nome ASC";

            MySqlConnection connection = DbConnection.GetConnection();

            List<Professor> professores = new List<Professor>();

            try
            {

                MySqlCommand command = new MySqlCommand(sql, connection);

                MySqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    Professor professor = new Professor();

                    professor.Id = reader.GetInt32("id");
                    professor.Nome = reader.GetString("Nome");
                    professor.Email = reader.GetString("Email");
                    professor.DataHoraRegistro = reader.GetDateTime("DataHoraRegistro");

                    professores.Add(professor);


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
            return professores;



        }

        public bool AtualizarProfessor(Professor professor)
        {

            // A senha só é alterada quando vem preenchida. O painel do administrador
            // omite o campo quando ele fica vazio, e gravar '' impedia o professor de entrar.
            bool alterarSenha = !string.IsNullOrWhiteSpace(professor.Senha);

            string sql = alterarSenha
                ? "update Professor set Nome = @nome, Email = @email, Senha = @senha, DataHoraRegistro = @dataHoraRegistro where Id = @id"
                : "update Professor set Nome = @nome, Email = @email, DataHoraRegistro = @dataHoraRegistro where Id = @id";

            MySqlConnection connection = DbConnection.GetConnection();

            try
            {
                MySqlCommand command = new MySqlCommand(sql, connection);
                command.Parameters.AddWithValue("@nome", professor.Nome);
                command.Parameters.AddWithValue("@email", professor.Email);
                command.Parameters.AddWithValue("@dataHoraRegistro", professor.DataHoraRegistro);
                command.Parameters.AddWithValue("@id", professor.Id);

                if (alterarSenha)
                {
                    command.Parameters.AddWithValue("@senha", professor.Senha);
                }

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


        public Professor LoginProfessor(string email, string senha)
        {
            string sql = $"SELECT * FROM Professor WHERE Email = '{email}' AND Senha = '{senha}'";

            MySqlConnection connection = DbConnection.GetConnection();

            try
            {
                MySqlCommand command = new MySqlCommand(sql, connection);
                MySqlDataReader reader = command.ExecuteReader();

                if (reader.Read())
                {
                    Professor professor = new Professor
                    {
                        Id = reader.GetInt32("Id"),
                        Nome = reader.GetString("Nome"),
                        Email = reader.GetString("Email"),
                        Senha = reader.GetString("Senha"), // você pode optar por não retornar a senha na resposta da API
                        DataHoraRegistro = reader.GetDateTime("DataHoraRegistro")
                    };

                    return professor;
                }

                return null;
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
