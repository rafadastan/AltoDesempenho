namespace StudySystem.Application.DTOs;

// ---------- Auth / Usuário ----------
public record CadastroInput(string Nome, string UserName, string Email, string Senha, bool AceiteLgpd);
public record LoginInput(string EmailOuUserName, string Senha);
public record RefreshInput(string RefreshToken);
public record ConfirmarEmailInput(string Email, string Codigo);
public record UsuarioOutput(Guid Id, string Nome, string UserName, string Email, bool EmailConfirmed, string Status, DateTime CreatedAt);
public record TokenOutput(string AccessToken, string RefreshToken, DateTime ExpiraEm, UsuarioOutput Usuario);

// ---------- Conteúdo Programático ----------
public record DisciplinaInput(string Nome, string? Sigla = null, short? OrdemEstrategia = null);
public record DisciplinaOutput(Guid Id, string Nome, string NomeNormalizado, string? Sigla, short? OrdemEstrategia, bool Ativo, IReadOnlyList<AliasOutput> Aliases);
public record AliasOutput(Guid Id, string Alias, string Origem, bool ConfirmadoPorUsuario);
public record TopicoInput(Guid DisciplinaId, string Nome, short Ordem);
public record TopicoOutput(Guid Id, Guid DisciplinaId, string Nome, string NomeNormalizado, short Ordem, bool Ativo);
public record SnapshotRaioXInput(string Nome, string? Descricao = null, string? Origem = null, DateOnly? DataReferencia = null);
public record ItemRaioXInput(string DisciplinaTexto, int Ordem, string TopicoTexto, int? Quantidade = null, decimal? Percentual = null, decimal? PercentualAcumulado = null, string? RevisaoTexto = null, DateOnly? RevisaoData = null);
public record ItemRaioXOutput(Guid Id, string DisciplinaTexto, short Ordem, string TopicoTexto, int? Quantidade, decimal? Percentual, decimal? PercentualAcumulado, string? RevisaoTexto, DateOnly? RevisaoData);
public record SnapshotRaioXOutput(Guid Id, string Nome, string? Descricao, string? Origem, DateOnly? DataReferencia, IReadOnlyList<ItemRaioXOutput> Itens);
public record AliasPendenteOutput(Guid Id, string AbaOrigem, string? CelulaOrigem, string TextoOriginal, string TextoNormalizado, string Status, Guid? DisciplinaSugeridaId);

// ---------- Planejamento ----------
public record PlanoEstudoInput(string Nome, int MetaSemanalSegundos);
public record MetaDiaInput(int DiaSemana, int MetaSegundos);
public record BlocoHorarioInput(int DiaSemana, TimeOnly HoraInicio, TimeOnly HoraFim, string TipoAtividade, string? Descricao = null, Guid? DisciplinaId = null);
public record BlocoFocoInput(string Origem, short Ordem, string DisciplinaTexto, string? Carga = null, int? QuantidadeBlocos = null, int? DuracaoBlocoMinutos = null, Guid? DisciplinaId = null);
public record PlanoEstudoOutput(Guid Id, string Nome, int MetaSemanalSegundos, int? MetaSemanalSnapshotSegundos, int? MetasDiariasInformadas, int CargaGradeSegundos, bool DivergenciaMetaCarga, bool Ativo, bool Historico, IReadOnlyList<MetaDiaOutput> MetasDias, IReadOnlyList<BlocoHorarioOutput> BlocosHorario, IReadOnlyList<BlocoFocoOutput> BlocosFoco);
public record MetaDiaOutput(int DiaSemana, int MetaSegundos);
public record BlocoHorarioOutput(Guid Id, int DiaSemana, TimeOnly HoraInicio, TimeOnly HoraFim, string TipoAtividade, Guid? DisciplinaId, string? Descricao, short Ordem);
public record BlocoFocoOutput(Guid Id, string Origem, short Ordem, string DisciplinaTexto, string? Carga, int? QuantidadeBlocos, int? DuracaoBlocoMinutos);
public record EstrategiaInput(string Nome, string Versao);
public record GrupoEstrategiaInput(short Numero, string Nome, int TotalQuestoes);
public record ItemEstrategiaInput(string DisciplinaTexto, int OrdemGlobal, int QuantidadeQuestoes, Guid? GrupoId = null, Guid? DisciplinaId = null, string? Dificuldade = null, bool NoCiclo = false, int? OrdemCiclo = null);
public record EstrategiaOutput(Guid Id, string Nome, string Versao, bool Ativa, int TotalQuestoes, IReadOnlyList<GrupoEstrategiaOutput> Grupos, IReadOnlyList<ItemEstrategiaOutput> Itens);
public record GrupoEstrategiaOutput(Guid Id, short Numero, string Nome, int TotalQuestoes);
public record ItemEstrategiaOutput(Guid Id, Guid? GrupoId, string DisciplinaTexto, short OrdemGlobal, int QuantidadeQuestoes, string? Dificuldade, bool NoCiclo, int? OrdemCiclo);

// ---------- Acompanhamento ----------
public record RegistroHorasInput(string PeriodoSemana, short Ano, int MetaSemanalSnapshotSegundos);
public record DiaHorasInput(int DiaSemana, int DuracaoSegundos);
public record RegistroHorasOutput(Guid Id, string PeriodoSemana, short Ano, int MetaSemanalSnapshotSegundos, int HorasCumpridasSegundos, decimal? PercentualCumprimento, bool AlertaMeta, IReadOnlyList<DiaHorasOutput> Dias);
public record DiaHorasOutput(int DiaSemana, int DuracaoSegundos);
public record DesempenhoTopicoInput(Guid TopicoId, Guid DisciplinaId, int TotalQuestoes, int Certas, int Erradas, int Brancas, string? StatusTexto = null);
public record DesempenhoTopicoOutput(Guid Id, Guid TopicoId, Guid DisciplinaId, string? StatusTexto, int TotalQuestoes, int Certas, int Erradas, int Brancas, decimal? Rendimento, bool AlertaRendimentoBaixo, IReadOnlyList<RevisaoOutput> Revisoes);
public record RevisaoOutput(short Numero, bool Concluida, DateOnly? Data);
public record RegistroAulaInput(DateOnly Data, int VideoAulaSegundos, string? DiaOriginal = null, int? TotalAulaSegundos = null);
public record RegistroAulaOutput(Guid Id, DateOnly Data, string? DiaOriginal, int VideoAulaSegundos, int TotalAulaSegundos, bool Concluido, int RepoAulaSegundos, int? Questoes, decimal? PontosLiquidos, decimal? HorasLiquidas, decimal? HorasEstudadas);

// ---------- Avaliação ----------
public record SimuladoInput(string Titulo, DateOnly? Data = null);
public record ResultadoDisciplinaInput(int Ordem, string DisciplinaTexto, int TotalQuestoes, int Certas, int Erradas, Guid? DisciplinaId = null, bool UsarExcecaoLimite51 = false);
public record SimuladoOutput(Guid Id, string Titulo, DateOnly? Data, int TotalQuestoes, int TotalCertas, int TotalErradas, int TotalEmBranco, decimal? RendimentoTotal, string? NivelTotal, IReadOnlyList<ResultadoDisciplinaOutput> Resultados);
public record ResultadoDisciplinaOutput(Guid Id, short Ordem, string DisciplinaTexto, int TotalQuestoes, int Certas, int Erradas, int EmBranco, decimal? Rendimento, string? Nivel);
public record ChecklistInput(string Nome, string? Observacao = null);
public record ItemChecklistInput(int Ordem, string DisciplinaTexto, string TopicoTexto, string? StatusTexto = null, string? Observacao = null, Guid? DisciplinaId = null);
public record ChecklistOutput(Guid Id, string Nome, string? Observacao, IReadOnlyList<ItemChecklistOutput> Itens);
public record ItemChecklistOutput(Guid Id, short Ordem, string DisciplinaTexto, string TopicoTexto, string? StatusTexto, string? Observacao);

// ---------- Materiais / Leitura ----------
public record MaterialInput(string Titulo, string Tipo, string? DisciplinaTexto = null, Guid? DisciplinaId = null, string? AutorProfessor = null, string? Editora = null, short? Ano = null);
public record MaterialOutput(Guid Id, string Titulo, string Tipo, string DisciplinaTexto, string? AutorProfessor, string? Editora, short? Ano);
public record ProgressoPdfInput(string Nome);
public record ItemProgressoPdfInput(int Ordem, string DisciplinaTexto, int TotalPDFs, int Lidos, DateOnly? UltimaLeitura = null, int? PendentesImportado = null, Guid? DisciplinaId = null);
public record ProgressoPdfOutput(Guid Id, string Nome, decimal IndicadorTotalQueFaltamLegado, decimal IndicadorPendentesReais, IReadOnlyList<ItemProgressoPdfOutput> Itens);
public record ItemProgressoPdfOutput(Guid Id, short Ordem, string DisciplinaTexto, int TotalPDFs, int Lidos, int Pendentes, int? PendentesImportado, bool HaDivergenciaPendentes, decimal? Progresso, DateOnly? UltimaLeitura);
public record AnaliseMateriaInput(string TemaPDF, string DisciplinaTexto, Guid? DisciplinaId = null, DateOnly? DataInicio = null, DateOnly? DataTermino = null, string? StatusTexto = null, DateOnly? UltimaRevisao = null, string? Observacoes = null);
public record AnaliseMateriaOutput(Guid Id, string TemaPDF, string DisciplinaTexto, DateOnly? DataInicio, DateOnly? DataTermino, string? StatusTexto, DateOnly? UltimaRevisao, string? Observacoes);

