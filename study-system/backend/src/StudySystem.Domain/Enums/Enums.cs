namespace StudySystem.Domain.Enums;

public enum StatusUsuario
{
    PENDENTE = 1,
    ATIVO = 2,
    BLOQUEADO = 3
}

public enum ProvedorLoginExterno
{
    GOOGLE = 1,
    APPLE = 2
}

public enum StatusAliasPendente
{
    PENDENTE = 1,
    CONFIRMADO = 2,
    IGNORADO = 3
}

public enum TipoAtividade
{
    REVISAO = 1,
    DISCIPLINA = 2,
    ALMOCO = 3,
    SIMULADO = 4,
    CORRECAO = 5,
    REDACAO = 6,
    OUTRO = 7
}

public enum OrigemBlocoFoco
{
    POSICAO = 1,
    DISCIPLINA_PRIORIZADA = 2
}

public enum Dificuldade
{
    I = 1,
    II = 2,
    III = 3
}

public enum NivelDesempenho
{
    Nivel1 = 1,
    Nivel2 = 2,
    Nivel3 = 3
}

