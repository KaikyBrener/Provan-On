using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ApiProvaOnline.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraints : Migration
    {
        // Os índices compostos são criados ANTES de apagar os simples (e, no Down,
        // os simples são recriados antes de apagar os compostos): o MySQL exige um
        // índice começando por IdAluno para a chave estrangeira e recusa o DropIndex
        // com "needed in a foreign key constraint" se não houver outro.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---- Prova.Codigo UNIQUE ----
            migrationBuilder.CreateIndex(
                name: "IX_Prova_Codigo",
                table: "Prova",
                column: "Codigo",
                unique: true);

            // ---- AlunoResposta: impedir 2+ respostas do mesmo aluno para a mesma pergunta ----
            migrationBuilder.CreateIndex(
                name: "IX_AlunoResposta_IdAluno_IdPergunta",
                table: "AlunoResposta",
                columns: new[] { "IdAluno", "IdPergunta" },
                unique: true);

            migrationBuilder.DropIndex(
                name: "IX_AlunoResposta_IdAluno",
                table: "AlunoResposta");

            // ---- AlunoRespostaObjetiva: impedir 2+ respostas do mesmo aluno para a mesma pergunta objetiva ----
            migrationBuilder.CreateIndex(
                name: "IX_AlunoRespostaObjetiva_IdAluno_IdPerguntaObjetiva",
                table: "AlunoRespostaObjetiva",
                columns: new[] { "IdAluno", "IdPerguntaObjetiva" },
                unique: true);

            migrationBuilder.DropIndex(
                name: "IX_AlunoRespostaObjetiva_IdAluno",
                table: "AlunoRespostaObjetiva");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Prova_Codigo",
                table: "Prova");

            migrationBuilder.CreateIndex(
                name: "IX_AlunoResposta_IdAluno",
                table: "AlunoResposta",
                column: "IdAluno");

            migrationBuilder.DropIndex(
                name: "IX_AlunoResposta_IdAluno_IdPergunta",
                table: "AlunoResposta");

            migrationBuilder.CreateIndex(
                name: "IX_AlunoRespostaObjetiva_IdAluno",
                table: "AlunoRespostaObjetiva",
                column: "IdAluno");

            migrationBuilder.DropIndex(
                name: "IX_AlunoRespostaObjetiva_IdAluno_IdPerguntaObjetiva",
                table: "AlunoRespostaObjetiva");
        }
    }
}
