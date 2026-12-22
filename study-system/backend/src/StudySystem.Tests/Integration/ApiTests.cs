using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using StudySystem.Infrastructure.Persistence;
using Xunit;

namespace StudySystem.Tests.Integration;

public class AuthAndCrudTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public AuthAndCrudTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CadastroConfirmacaoLoginEMe()
    {
        var client = _factory.CreateClient();
        var email = $"login_{Guid.NewGuid():N}@exemplo.com";
        var userName = $"user_{Guid.NewGuid():N}"[..20];

        var cadastro = await client.PostAsJsonAsync("/api/v1/auth/cadastro", new
        {
            nome = "Maria",
            userName,
            email,
            senha = "Senha1234",
            aceiteLgpd = true
        });
        cadastro.StatusCode.Should().Be(HttpStatusCode.Created);

        // Login antes de confirmar deve falhar (422)
        var loginAntes = await client.PostAsJsonAsync("/api/v1/auth/login", new { emailOuUserName = email, senha = "Senha1234" });
        loginAntes.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var codigo = _factory.EmailSender.Codigos[email];
        var confirmar = await client.PostAsJsonAsync("/api/v1/auth/confirmar-email", new { email, codigo });
        confirmar.StatusCode.Should().Be(HttpStatusCode.OK, await confirmar.Content.ReadAsStringAsync());
        var token = (await confirmar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        token.Should().NotBeNullOrWhiteSpace();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { emailOuUserName = userName, senha = "Senha1234" });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var me = await client.GetAsync("/api/v1/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await me.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("email").GetString().Should().Be(email);
    }

    [Fact]
    public async Task RotaProtegidaSemTokenRetorna401()
    {
        var client = _factory.CreateClient();
        var resposta = await client.GetAsync("/api/v1/disciplinas");
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task IsolamentoMultiTenant_OutroUsuarioRecebe404()
    {
        var clienteA = await TestHelpers.CriarClienteAutenticadoAsync(_factory, $"a_{Guid.NewGuid():N}@exemplo.com", $"a_{Guid.NewGuid():N}"[..20]);
        var clienteB = await TestHelpers.CriarClienteAutenticadoAsync(_factory, $"b_{Guid.NewGuid():N}@exemplo.com", $"b_{Guid.NewGuid():N}"[..20]);

        var criar = await clienteA.PostAsJsonAsync("/api/v1/disciplinas", new { nome = "Língua Portuguesa", sigla = "LP", ordemEstrategia = 1 });
        criar.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var listarB = await clienteB.GetFromJsonAsync<JsonElement>("/api/v1/disciplinas");
        listarB.GetArrayLength().Should().Be(0);

        var obterB = await clienteB.GetAsync($"/api/v1/disciplinas/{id}");
        obterB.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SimuladoCalculaTotaisViaApi()
    {
        var client = await TestHelpers.CriarClienteAutenticadoAsync(_factory, $"s_{Guid.NewGuid():N}@exemplo.com", $"s_{Guid.NewGuid():N}"[..20]);

        var criar = await client.PostAsJsonAsync("/api/v1/simulados", new { titulo = "Simulado PF", data = "2026-12-20" });
        criar.StatusCode.Should().Be(HttpStatusCode.Created);
        var simuladoId = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var add = await client.PostAsJsonAsync($"/api/v1/simulados/{simuladoId}/resultados", new
        {
            ordem = 1,
            disciplinaTexto = "Língua Portuguesa",
            totalQuestoes = 10,
            certas = 8,
            erradas = 2
        });
        add.StatusCode.Should().Be(HttpStatusCode.Created);

        var simulado = await client.GetFromJsonAsync<JsonElement>($"/api/v1/simulados/{simuladoId}");
        simulado.GetProperty("totalQuestoes").GetInt32().Should().Be(10);
        simulado.GetProperty("totalEmBranco").GetInt32().Should().Be(0);
        simulado.GetProperty("rendimentoTotal").GetDecimal().Should().Be(0.8m);
        simulado.GetProperty("nivelTotal").GetString().Should().Be("Nivel3");
    }

    [Fact]
    public async Task RegistroAulaQuestoesZeroZeraPontosLiquidos()
    {
        var client = await TestHelpers.CriarClienteAutenticadoAsync(_factory, $"r_{Guid.NewGuid():N}@exemplo.com", $"r_{Guid.NewGuid():N}"[..20]);

        var criar = await client.PostAsJsonAsync("/api/v1/registros-aula", new { data = "2026-12-21", videoAulaSegundos = 36000 });
        criar.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var questoes = await client.PutAsJsonAsync($"/api/v1/registros-aula/{id}/questoes", new { questoes = 0, pontosLiquidos = 99 });
        questoes.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await questoes.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("concluido").GetBoolean().Should().BeTrue();
        body.GetProperty("repoAulaSegundos").GetInt32().Should().Be(0);
        body.GetProperty("pontosLiquidos").GetDecimal().Should().Be(0m);
    }

    [Fact]
    public async Task ValidacaoDeEntradaRetorna400ComErrors()
    {
        var client = await TestHelpers.CriarClienteAutenticadoAsync(_factory, $"v_{Guid.NewGuid():N}@exemplo.com", $"v_{Guid.NewGuid():N}"[..20]);

        var resposta = await client.PostAsJsonAsync("/api/v1/disciplinas", new { nome = "" });
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("code").GetString().Should().Be("VALIDACAO_INVALIDA");
        body.TryGetProperty("errors", out _).Should().BeTrue();
    }

    [Fact]
    public async Task PlanoEstudoAceitaPayloadDoFrontendEPublica()
    {
        var client = await TestHelpers.CriarClienteAutenticadoAsync(_factory, $"p_{Guid.NewGuid():N}@exemplo.com", $"p_{Guid.NewGuid():N}"[..20]);

        var criar = await client.PostAsJsonAsync("/api/v1/planos-estudo", new { nome = "Plano PF", metaSemanalSegundos = 7200 });
        criar.StatusCode.Should().Be(HttpStatusCode.Created, await criar.Content.ReadAsStringAsync());
        var planoId = (await criar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Soma das metas diárias precisa bater com a meta semanal para publicar.
        var meta1 = await client.PostAsJsonAsync($"/api/v1/planos-estudo/{planoId}/metas-dia", new { diaSemana = 1, metaSegundos = 3600 });
        meta1.StatusCode.Should().Be(HttpStatusCode.Created, await meta1.Content.ReadAsStringAsync());
        var meta2 = await client.PostAsJsonAsync($"/api/v1/planos-estudo/{planoId}/metas-dia", new { diaSemana = 2, metaSegundos = 3600 });
        meta2.StatusCode.Should().Be(HttpStatusCode.Created, await meta2.Content.ReadAsStringAsync());

        // Horários no formato HH:mm, como o frontend envia.
        var bloco = await client.PostAsJsonAsync($"/api/v1/planos-estudo/{planoId}/blocos-horario", new
        {
            diaSemana = 1,
            horaInicio = "08:00",
            horaFim = "10:00",
            tipoAtividade = "DISCIPLINA",
            descricao = "Teoria + exercícios"
        });
        bloco.StatusCode.Should().Be(HttpStatusCode.Created, await bloco.Content.ReadAsStringAsync());

        var foco = await client.PostAsJsonAsync($"/api/v1/planos-estudo/{planoId}/blocos-foco", new
        {
            origem = "POSICAO",
            ordem = 1,
            disciplinaTexto = "Direito Constitucional",
            carga = "20%",
            quantidadeBlocos = 2,
            duracaoBlocoMinutos = 50
        });
        foco.StatusCode.Should().Be(HttpStatusCode.Created, await foco.Content.ReadAsStringAsync());

        var publicar = await client.PostAsync($"/api/v1/planos-estudo/{planoId}/publicar", null);
        publicar.StatusCode.Should().Be(HttpStatusCode.OK, await publicar.Content.ReadAsStringAsync());
        var plano = await publicar.Content.ReadFromJsonAsync<JsonElement>();
        plano.GetProperty("ativo").GetBoolean().Should().BeTrue();
        plano.GetProperty("cargaGradeSegundos").GetInt32().Should().Be(7200);
        plano.GetProperty("divergenciaMetaCarga").GetBoolean().Should().BeFalse();
    }
}
