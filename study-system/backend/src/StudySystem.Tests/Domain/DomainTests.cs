using FluentAssertions;
using StudySystem.Domain.Contexts.Acompanhamento;
using StudySystem.Domain.Contexts.Avaliacao;
using StudySystem.Domain.Contexts.ConteudoProgramatico;
using StudySystem.Domain.Contexts.IdentidadeAcesso;
using StudySystem.Domain.Contexts.MateriaisLeitura;
using StudySystem.Domain.Contexts.Planejamento;
using StudySystem.Domain.Enums;
using StudySystem.Domain.Services;
using Xunit;

namespace StudySystem.Tests.Domain;

public class CalculadoraRendimentoSimuladoTests
{
    [Theory]
    [InlineData(100, 80, 20, 0, 0.80, NivelDesempenho.Nivel3)]
    [InlineData(100, 79, 21, 0, 0.79, NivelDesempenho.Nivel2)]
    [InlineData(100, 50, 30, 20, 0.50, NivelDesempenho.Nivel2)]
    [InlineData(100, 49, 30, 21, 0.49, NivelDesempenho.Nivel1)]
    public void CalcularNivel_RespeitaLimites(int total, int certas, int erradas, int brancas, decimal rendimentoEsperado, NivelDesempenho nivelEsperado)
    {
        var emBranco = CalculadoraRendimentoSimulado.CalcularEmBranco(total, certas, erradas);
        emBranco.Should().Be(brancas);
        var rendimento = CalculadoraRendimentoSimulado.CalcularRendimento(certas, total);
        rendimento.Should().Be(rendimentoEsperado);
        CalculadoraRendimentoSimulado.CalcularNivel(rendimento).Should().Be(nivelEsperado);
    }

    [Fact]
    public void CalcularNivel_ExcecaoHistorica51PorCento()
    {
        CalculadoraRendimentoSimulado.CalcularNivel(0.505m, usarExcecaoLimite51: true).Should().Be(NivelDesempenho.Nivel1);
        CalculadoraRendimentoSimulado.CalcularNivel(0.505m, usarExcecaoLimite51: false).Should().Be(NivelDesempenho.Nivel2);
    }

    [Fact]
    public void Simulado_AgregaResultados()
    {
        var simulado = Simulado.Criar(Guid.NewGuid(), "Simulado 1", new DateOnly(2026, 12, 1));
        simulado.AdicionarResultado(1, "Língua Portuguesa", 10, 8, 2);
        simulado.AdicionarResultado(2, "Direito Constitucional", 10, 4, 5);

        simulado.TotalQuestoes.Should().Be(20);
        simulado.TotalCertas.Should().Be(12);
        simulado.TotalErradas.Should().Be(7);
        simulado.TotalEmBranco.Should().Be(1);
        simulado.RendimentoTotal.Should().Be(0.60m);
        simulado.NivelTotal.Should().Be(NivelDesempenho.Nivel2);
        simulado.Resultados[1].EmBranco.Should().Be(1);
    }

    [Fact]
    public void Simulado_RejeitaCertasMaisErradasMaiorQueTotal()
    {
        var simulado = Simulado.Criar(Guid.NewGuid(), "Simulado inválido");
        var acao = () => simulado.AdicionarResultado(1, "LP", 10, 8, 5);
        acao.Should().Throw<StudySystem.Domain.Common.DomainException>();
    }
}

public class RegistroAulaTests
{
    [Fact]
    public void RegrasDeConclusaoEReposicao()
    {
        var aula = RegistroAula.Criar(Guid.NewGuid(), new DateOnly(2026, 12, 1), 9 * 3600);
        aula.Concluido.Should().BeFalse();
        aula.RepoAulaSegundos.Should().Be(-3600);

        aula.AtualizarVideoAula(12 * 3600);
        aula.Concluido.Should().BeTrue();
        aula.RepoAulaSegundos.Should().Be(2 * 3600);
    }

    [Fact]
    public void QuestoesZero_ZeraPontosLiquidos_QuestoesPositivasPermiteManual()
    {
        var aula = RegistroAula.Criar(Guid.NewGuid(), new DateOnly(2026, 12, 1), 3600);
        aula.DefinirQuestoes(0, 10m);
        aula.PontosLiquidos.Should().Be(0m);

        aula.DefinirQuestoes(20, 7.5m);
        aula.Questoes.Should().Be(20);
        aula.PontosLiquidos.Should().Be(7.5m);
    }
}

public class ProgressoLeituraPdfTests
{
    [Fact]
    public void CalculaPendentesEIndicadores()
    {
        var progresso = ProgressoLeituraPDF.Criar(Guid.NewGuid(), "PDFs 2026");
        progresso.AdicionarItem(1, "Português", 10, 6);
        progresso.AdicionarItem(2, "Direito", 10, 2);
        progresso.AdicionarItem(3, "Arquivologia", 11, 11, pendentesImportado: 5);

        progresso.Itens[0].Pendentes.Should().Be(4);
        progresso.Itens[2].PendentesImportado.Should().Be(5);
        progresso.Itens[2].HaDivergenciaPendentes.Should().BeTrue();
        progresso.Itens[2].Pendentes.Should().Be(0);

        // Pendentes reais = (4 + 8 + 0) / 31 = 0.3871
        progresso.IndicadorPendentesReais.Should().Be(Math.Round(12m / 31m, 4, MidpointRounding.AwayFromZero));
    }
}

public class ControleHorasTests
{
    [Fact]
    public void CalculaPercentualEAlerta()
    {
        var registro = RegistroHorasSemanal.Criar(Guid.NewGuid(), "Semana 1", 2026, 42 * 3600);
        registro.DefinirDia(1, 6 * 3600);
        registro.DefinirDia(2, 6 * 3600);

        registro.HorasCumpridasSegundos.Should().Be(12 * 3600);
        registro.PercentualCumprimento.Should().BeLessThan(0.90m);
        registro.AlertaMeta.Should().BeTrue();

        registro.DefinirDia(3, 30 * 3600);
        registro.PercentualCumprimento.Should().Be(1m);
        registro.AlertaMeta.Should().BeFalse();
    }

    [Fact]
    public void MetaZero_RetornaPercentualNulo()
    {
        var registro = RegistroHorasSemanal.Criar(Guid.NewGuid(), "Semana 2", 2026, 0);
        registro.PercentualCumprimento.Should().BeNull();
        registro.AlertaMeta.Should().BeFalse();
    }
}

public class PlanoEstudoTests
{
    [Fact]
    public void CargaGrade_IgnoraAlmoco_EDetectaDivergencia()
    {
        var plano = PlanoEstudoSemanal.Criar(Guid.NewGuid(), "Plano 2026", 42 * 3600);
        plano.AdicionarBlocoHorario(1, new TimeOnly(8, 0), new TimeOnly(10, 0), TipoAtividade.DISCIPLINA);
        plano.AdicionarBlocoHorario(1, new TimeOnly(12, 0), new TimeOnly(13, 0), TipoAtividade.ALMOCO);

        plano.CargaGradeSegundos.Should().Be(2 * 3600);
        plano.DivergenciaMetaCarga.Should().BeTrue();
    }

    [Fact]
    public void Publicar_ExigeMetaSemanalIgualSomaDasDiarias()
    {
        var plano = PlanoEstudoSemanal.Criar(Guid.NewGuid(), "Plano", 10 * 3600);
        plano.AdicionarMetaDia(1, 5 * 3600);
        plano.AdicionarMetaDia(2, 4 * 3600);
        var acao = () => plano.Publicar();
        acao.Should().Throw<StudySystem.Domain.Common.DomainException>();

        plano.AdicionarMetaDia(3, 1 * 3600);
        plano.Publicar();
        plano.Ativo.Should().BeTrue();
    }

    [Fact]
    public void BlocosHorario_NaoPodemSobrepor()
    {
        var plano = PlanoEstudoSemanal.Criar(Guid.NewGuid(), "Plano", 10 * 3600);
        plano.AdicionarBlocoHorario(1, new TimeOnly(8, 0), new TimeOnly(10, 0), TipoAtividade.DISCIPLINA);
        var acao = () => plano.AdicionarBlocoHorario(1, new TimeOnly(9, 0), new TimeOnly(11, 0), TipoAtividade.REVISAO);
        acao.Should().Throw<StudySystem.Domain.Common.DomainException>();
    }
}

public class DesempenhoTopicoTests
{
    [Fact]
    public void CalculaRendimentoEValidaStatus()
    {
        var desempenho = DesempenhoTopico.Criar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 20, 12, 5, 3, "Em andamento");
        desempenho.Rendimento.Should().Be(0.60m);
        desempenho.StatusTexto.Should().Be("Em andamento");

        var acao = () => desempenho.DefinirStatus(new string('a', 61));
        acao.Should().Throw<StudySystem.Domain.Common.DomainException>();
    }

    [Fact]
    public void RevisoesAceitamApenas1a5()
    {
        var desempenho = DesempenhoTopico.Criar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        desempenho.MarcarRevisao(1, true, new DateOnly(2026, 12, 1));
        desempenho.MarcarRevisao(5, true);
        desempenho.Revisoes.Should().HaveCount(2);
        var acao = () => desempenho.MarcarRevisao(6, true);
        acao.Should().Throw<StudySystem.Domain.Common.DomainException>();
    }
}

public class NormalizadorTextoTests
{
    [Theory]
    [InlineData("  Língua   Portuguesa ", "lingua portuguesa")]
    [InlineData("RACIOCÍNIO LÓGICO", "raciocinio logico")]
    [InlineData("Contabilidade", "contabilidade")]
    public void NormalizaCaixaAcentoEspacos(string entrada, string esperado)
    {
        NormalizadorTexto.Normalizar(entrada).Should().Be(esperado);
    }
}

public class SnapshotRaioXTests
{
    [Fact]
    public void RecalculaPercentualEAcumulado()
    {
        var snapshot = SnapshotRaioX.Criar(Guid.NewGuid(), "Raio X PF");
        snapshot.AdicionarItem("Português", 1, "Interpretação", quantidade: 30);
        snapshot.AdicionarItem("Português", 2, "Gramática", quantidade: 10);
        snapshot.AdicionarItem("Português", 3, "Redação", quantidade: 10);
        snapshot.RecalcularPercentuais();

        snapshot.Itens[0].Percentual.Should().Be(0.60m);
        snapshot.Itens[0].PercentualAcumulado.Should().Be(0.60m);
        snapshot.Itens[1].Percentual.Should().Be(0.20m);
        snapshot.Itens[1].PercentualAcumulado.Should().Be(0.80m);
        snapshot.Itens[2].PercentualAcumulado.Should().Be(1.00m);
    }
}

public class UsuarioTests
{
    [Fact]
    public void OTP_ExpiraApos5Tentativas()
    {
        var usuario = Usuario.CriarLocal("Rafael", "rafael", "rafael@exemplo.com", "hash", DateTime.UtcNow);
        var agora = DateTime.UtcNow;
        usuario.GerarCodigoVerificacao("hash-otp", agora);

        for (var i = 0; i < 5; i++)
            usuario.ValidarCodigoVerificacao("errado", agora.AddSeconds(1 + i)).Should().BeFalse();

        usuario.ValidarCodigoVerificacao("hash-otp", agora.AddSeconds(10)).Should().BeFalse();
    }

    [Fact]
    public void OTP_ValidoConfirmaEmailETornaAtivo()
    {
        var usuario = Usuario.CriarLocal("Rafael", "rafael", "rafael@exemplo.com", "hash", DateTime.UtcNow);
        var agora = DateTime.UtcNow;
        usuario.GerarCodigoVerificacao("hash-otp", agora);

        usuario.ValidarCodigoVerificacao("hash-otp", agora.AddMinutes(1)).Should().BeTrue();
        usuario.EmailConfirmed.Should().BeTrue();
        usuario.Status.Should().Be(StatusUsuario.ATIVO);
        usuario.PodeAutenticarLocal().Should().BeTrue();
    }

    [Fact]
    public void RefreshToken_RotacaoEReusoRevogaFamilia()
    {
        var usuario = Usuario.CriarLocal("Rafael", "rafael", "rafael@exemplo.com", "hash", DateTime.UtcNow);
        var agora = DateTime.UtcNow;
        var rt1 = usuario.EmitirRefreshToken("h1", agora);

        var rt2 = usuario.RotacionarRefreshToken("h1", "h2", agora.AddMinutes(1));
        rt2.TokenHash.Should().Be("h2");
        usuario.RefreshTokens.Single(t => t.TokenHash == "h1").RevogadoEm.Should().NotBeNull();

        var acao = () => usuario.RotacionarRefreshToken("h1", "h3", agora.AddMinutes(2));
        acao.Should().Throw<StudySystem.Domain.Common.DomainException>();
        usuario.RefreshTokens.Where(t => t.TokenHash == "h2").Single().RevogadoEm.Should().NotBeNull();
    }
}
