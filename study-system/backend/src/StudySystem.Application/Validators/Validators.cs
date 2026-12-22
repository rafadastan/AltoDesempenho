using FluentValidation;
using StudySystem.Application.Common;
using StudySystem.Application.DTOs;

namespace StudySystem.Application.Validators;

public static class ValidacaoExtensions
{
    public static async Task ValidarAsync<T>(this IValidator<T> validator, T instancia, CancellationToken ct = default)
    {
        var resultado = await validator.ValidateAsync(instancia, ct);
        if (resultado.IsValid) return;
        var erros = resultado.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        throw new ValidacaoException(erros);
    }
}

public class CadastroInputValidator : AbstractValidator<CadastroInput>
{
    public CadastroInputValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(120);
        RuleFor(x => x.UserName).NotEmpty().Matches(@"^[A-Za-z0-9._-]{3,60}$")
            .WithMessage("UserName deve ter 3 a 60 caracteres (letras, números, ponto, hífen ou underscore).");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(180);
        RuleFor(x => x.Senha).NotEmpty().MinimumLength(8)
            .Matches(@"[A-Za-z]").WithMessage("Senha deve conter ao menos uma letra.")
            .Matches(@"\d").WithMessage("Senha deve conter ao menos um número.");
        RuleFor(x => x.AceiteLgpd).Must(v => v).WithMessage("Aceite da política de privacidade (LGPD) é obrigatório.");
    }
}

public class LoginInputValidator : AbstractValidator<LoginInput>
{
    public LoginInputValidator()
    {
        RuleFor(x => x.EmailOuUserName).NotEmpty();
        RuleFor(x => x.Senha).NotEmpty();
    }
}

public class ConfirmarEmailInputValidator : AbstractValidator<ConfirmarEmailInput>
{
    public ConfirmarEmailInputValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Codigo).NotEmpty().Length(6).Matches(@"^\d{6}$").WithMessage("Código OTP deve ter 6 dígitos.");
    }
}

public class DisciplinaInputValidator : AbstractValidator<DisciplinaInput>
{
    public DisciplinaInputValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sigla).MaximumLength(10).When(x => x.Sigla is not null);
        RuleFor(x => x.OrdemEstrategia).InclusiveBetween((short)1, (short)10).When(x => x.OrdemEstrategia.HasValue);
    }
}

public class TopicoInputValidator : AbstractValidator<TopicoInput>
{
    public TopicoInputValidator()
    {
        RuleFor(x => x.DisciplinaId).NotEmpty();
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Ordem).GreaterThan((short)0);
    }
}

public class PlanoEstudoInputValidator : AbstractValidator<PlanoEstudoInput>
{
    public PlanoEstudoInputValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(200);
        RuleFor(x => x.MetaSemanalSegundos).GreaterThanOrEqualTo(0);
    }
}

public class SimuladoInputValidator : AbstractValidator<SimuladoInput>
{
    public SimuladoInputValidator()
    {
        RuleFor(x => x.Titulo).NotEmpty().MaximumLength(200);
    }
}

public class ResultadoDisciplinaInputValidator : AbstractValidator<ResultadoDisciplinaInput>
{
    public ResultadoDisciplinaInputValidator()
    {
        RuleFor(x => x.Ordem).GreaterThan(0);
        RuleFor(x => x.DisciplinaTexto).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TotalQuestoes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Certas).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Erradas).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Certas + x.Erradas).LessThanOrEqualTo(x => x.TotalQuestoes)
            .WithMessage("Certas + erradas não pode exceder o total de questões.");
    }
}

public class RegistroAulaInputValidator : AbstractValidator<RegistroAulaInput>
{
    public RegistroAulaInputValidator()
    {
        RuleFor(x => x.VideoAulaSegundos).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TotalAulaSegundos).GreaterThan(0).When(x => x.TotalAulaSegundos.HasValue);
    }
}

public class MaterialInputValidator : AbstractValidator<MaterialInput>
{
    public MaterialInputValidator()
    {
        RuleFor(x => x.Titulo).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Tipo).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Ano).InclusiveBetween((short)1900, (short)2100).When(x => x.Ano.HasValue);
    }
}

public class AnaliseMateriaInputValidator : AbstractValidator<AnaliseMateriaInput>
{
    public AnaliseMateriaInputValidator()
    {
        RuleFor(x => x.TemaPDF).NotEmpty().MaximumLength(300);
        RuleFor(x => x.DisciplinaTexto).NotEmpty().MaximumLength(200);
        RuleFor(x => x).Must(x => !x.DataInicio.HasValue || !x.DataTermino.HasValue || x.DataTermino >= x.DataInicio)
            .WithMessage("Data de término deve ser posterior ou igual à data de início.");
    }
}

