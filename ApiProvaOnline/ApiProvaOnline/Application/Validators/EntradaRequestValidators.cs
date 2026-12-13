using ApiProvaOnline.Application.DTOs.Requests;
using FluentValidation;

namespace ApiProvaOnline.Application.Validators
{
    public class ProvaRequestValidator : AbstractValidator<ProvaRequest>
    {
        public ProvaRequestValidator()
        {
            RuleFor(p => p.Titulo)
                .NotEmpty().WithMessage("O título da prova é obrigatório.")
                .MaximumLength(100).WithMessage("O título não pode ter mais de 100 caracteres.");

            RuleFor(p => p.DataHoraInicio)
                .NotEmpty().WithMessage("A data/hora de início é obrigatória.");

            RuleFor(p => p.DataHoraFim)
                .NotEmpty().WithMessage("A data/hora de fim é obrigatória.")
                .GreaterThan(p => p.DataHoraInicio).WithMessage("A data/hora de fim deve ser posterior à de início.");
        }
    }

    public class AlunoRequestValidator : AbstractValidator<AlunoRequest>
    {
        public AlunoRequestValidator()
        {
            RuleFor(a => a.Nome)
                .NotEmpty().WithMessage("O nome do aluno é obrigatório.")
                .MaximumLength(100).WithMessage("O nome não pode ter mais de 100 caracteres.");

            RuleFor(a => a.DataNascimento)
                .NotEmpty().WithMessage("A data de nascimento é obrigatória.")
                .LessThan(DateTime.Today).WithMessage("A data de nascimento deve ser no passado.");

            RuleFor(a => a.IdProva)
                .GreaterThan(0).When(a => a.IdProva.HasValue).WithMessage("Prova inválida.");
        }
    }

    public class PerguntaRequestValidator : AbstractValidator<PerguntaRequest>
    {
        public PerguntaRequestValidator()
        {
            RuleFor(p => p.Titulo)
                .NotEmpty().WithMessage("O título da pergunta é obrigatório.")
                .MaximumLength(500).WithMessage("O título não pode ter mais de 500 caracteres.");

            RuleFor(p => p.Descricao)
                .NotEmpty().WithMessage("O enunciado é obrigatório.")
                .MaximumLength(500).WithMessage("O enunciado não pode ter mais de 500 caracteres.");

            RuleFor(p => p.Pontuacao)
                .GreaterThan(0).WithMessage("A pontuação deve ser maior que zero.");

            RuleFor(p => p.IdProva)
                .GreaterThan(0).WithMessage("A prova é obrigatória.");
        }
    }

    public class PerguntaObjetivaRequestValidator : AbstractValidator<PerguntaObjetivaRequest>
    {
        private static readonly string[] OpcoesValidas = { "A", "B", "C", "D" };

        public PerguntaObjetivaRequestValidator()
        {
            RuleFor(p => p.Titulo)
                .NotEmpty().WithMessage("O título da pergunta é obrigatório.")
                .MaximumLength(500).WithMessage("O título não pode ter mais de 500 caracteres.");

            RuleFor(p => p.Descricao)
                .NotEmpty().WithMessage("O enunciado é obrigatório.")
                .MaximumLength(500).WithMessage("O enunciado não pode ter mais de 500 caracteres.");

            RuleFor(p => p.OpcaoA).NotEmpty().MaximumLength(500).WithMessage("A opção A é obrigatória (até 500 caracteres).");
            RuleFor(p => p.OpcaoB).NotEmpty().MaximumLength(500).WithMessage("A opção B é obrigatória (até 500 caracteres).");
            RuleFor(p => p.OpcaoC).NotEmpty().MaximumLength(500).WithMessage("A opção C é obrigatória (até 500 caracteres).");
            RuleFor(p => p.OpcaoD).NotEmpty().MaximumLength(500).WithMessage("A opção D é obrigatória (até 500 caracteres).");

            RuleFor(p => p.OpcaoCorreta)
                .Must(o => OpcoesValidas.Contains(o?.Trim().ToUpperInvariant()))
                .WithMessage("A opção correta deve ser A, B, C ou D.");

            RuleFor(p => p.Pontuacao)
                .GreaterThan(0).WithMessage("A pontuação deve ser maior que zero.");

            RuleFor(p => p.IdProva)
                .GreaterThan(0).WithMessage("A prova é obrigatória.");
        }
    }

    public class CadastrarRespostaDiscursivaRequestValidator : AbstractValidator<CadastrarRespostaDiscursivaRequest>
    {
        public CadastrarRespostaDiscursivaRequestValidator()
        {
            RuleFor(r => r.IdPergunta)
                .GreaterThan(0).WithMessage("A pergunta é obrigatória.");

            RuleFor(r => r.Resposta)
                .NotEmpty().WithMessage("A resposta não pode ficar em branco.")
                .MaximumLength(500).WithMessage("A resposta não pode ter mais de 500 caracteres.");
        }
    }

    public class CadastrarUsuarioRequestValidator : AbstractValidator<CadastrarUsuarioRequest>
    {
        public CadastrarUsuarioRequestValidator()
        {
            RuleFor(u => u.Nome)
                .NotEmpty().WithMessage("O nome é obrigatório.")
                .MaximumLength(150).WithMessage("O nome não pode ter mais de 150 caracteres.");

            RuleFor(u => u.Email)
                .NotEmpty().WithMessage("O e-mail é obrigatório.")
                .EmailAddress().WithMessage("O e-mail informado não é válido.")
                .MaximumLength(150).WithMessage("O e-mail não pode ter mais de 150 caracteres.");

            RuleFor(u => u.Senha)
                .NotEmpty().WithMessage("A senha é obrigatória.")
                .MinimumLength(6).WithMessage("A senha deve ter pelo menos 6 caracteres.");
        }
    }

    public class AtualizarUsuarioRequestValidator : AbstractValidator<AtualizarUsuarioRequest>
    {
        public AtualizarUsuarioRequestValidator()
        {
            RuleFor(u => u.Nome)
                .NotEmpty().WithMessage("O nome é obrigatório.")
                .MaximumLength(150).WithMessage("O nome não pode ter mais de 150 caracteres.");

            RuleFor(u => u.Email)
                .NotEmpty().WithMessage("O e-mail é obrigatório.")
                .EmailAddress().WithMessage("O e-mail informado não é válido.")
                .MaximumLength(150).WithMessage("O e-mail não pode ter mais de 150 caracteres.");

            RuleFor(u => u.Senha)
                .MinimumLength(6).WithMessage("A senha deve ter pelo menos 6 caracteres.")
                .When(u => !string.IsNullOrEmpty(u.Senha));
        }
    }

    public class AtualizarPontuacaoRequestValidator : AbstractValidator<AtualizarPontuacaoRequest>
    {
        public AtualizarPontuacaoRequestValidator()
        {
            RuleFor(r => r.PontuacaoFinal)
                .GreaterThanOrEqualTo(0).WithMessage("A pontuação não pode ser negativa.");
        }
    }
}
