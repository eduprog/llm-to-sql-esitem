---
name: rabbitmq-messaging
description: Instrui como implementar mensageria com RabbitMQ via MassTransit dentro de Vertical Slices. Cobre eventos de domínio, consumers, publishers com Outbox Pattern e integração com o padrão IEssencialEndpoint/Servico do projeto.
triggers:
  - publicar evento
  - consumer
  - evento de domínio
  - mensagem assíncrona
  - rabbitmq
  - masstransit
  - outbox
  - integração assíncrona
  - processar mensagem
---

# Skill: RabbitMQ + MassTransit — Vertical Slices

## Localização dos Arquivos dentro da Feature

```
Features/
└── Pedidos/
    ├── Incluir/
    │   ├── PedidoIncluirEndpoint.cs
    │   ├── PedidoIncluirRequisicao.cs
    │   ├── PedidoIncluirValidator.cs
    │   └── PedidoCriadoEvento.cs           ← evento publicado por esta ação
    └── Consumers/
        └── PagamentoConfirmadoConsumer.cs  ← reage a evento de outra feature
```

## Checklist: Publicar um Evento
- [ ] `record` imutável com `OcorridoEm` e `Versao`
- [ ] Nomeado como `{Entidade}{AcaoPassado}Evento`
- [ ] `IPublishEndpoint` injetado no **Servico** (não no Endpoint)
- [ ] `await publicador.Publish(...)` chamado ANTES do `SaveChangesAsync`
- [ ] Outbox captura automaticamente na mesma transação EF Core
- [ ] Não encapsular o Publish em try/catch — Outbox garante atomicidade

## Checklist: Criar um Consumer

- [ ] Criar em `Features/{Recurso}/Consumers/` 
- [ ] Implementar `IConsumer<TEvento>`
- [ ] Consumer é entry point apenas — delegar para Servico
- [ ] Idempotência garantida no Servico destino
- [ ] DLQ existente: `{nome-consumer-kebab-case}_error`
- [ ] Registrado automaticamente via `AddConsumersFromNamespaceContaining`

## Template: Evento de Domínio
```csharp
// Features/Pedidos/Incluir/PedidoCriadoEvento.cs
public record PedidoCriadoEvento
{
    public required Guid            PedidoId   { get; init; }
    public required Guid            UsuarioId  { get; init; }
    public required decimal         Valor      { get; init; }
    public required string          Moeda      { get; init; }
    public required DateTimeOffset  OcorridoEm { get; init; }
    public int Versao { get; init; } = 1;
}
```

## Template: Publicar no Servico
```csharp
public class PedidoServico(
    AppDbContext db,
    IPublishEndpoint publicador) : IPedidoServico
{
    public async Task<Result<Guid>> IncluirPedidoAsync(
        PedidoIncluirRequisicao requisicao,
        CancellationToken cancellationToken)
    {
        var pedido = Pedido.Criar(requisicao.UsuarioId, requisicao.Itens);
        db.Pedidos.Add(pedido);

        await publicador.Publish(new PedidoCriadoEvento
        {
            PedidoId   = pedido.Id,
            UsuarioId  = requisicao.UsuarioId,
            Valor      = pedido.ValorTotal,
            Moeda      = "BRL",
            OcorridoEm = DateTimeOffset.UtcNow,
        }, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return Result.Success(pedido.Id);
    }
}
```

## Template: Consumer
```csharp
// Features/Pagamentos/Consumers/PedidoCriadoConsumer.cs
public sealed class PedidoCriadoConsumer(
    IPagamentoServico servico,
    ILogger<PedidoCriadoConsumer> logger) : IConsumer<PedidoCriadoEvento>
{
    public async Task Consume(ConsumeContext<PedidoCriadoEvento> context)
    {
        var mensagem = context.Message;

        logger.LogInformation(
            "Recebido {Evento}: PedidoId={PedidoId}, Versao={Versao}",
            nameof(PedidoCriadoEvento), mensagem.PedidoId, mensagem.Versao);

        var requisicao = new IniciarPagamentoRequisicao(
            mensagem.PedidoId, mensagem.Valor, mensagem.Moeda);

        await servico.IniciarPagamentoAsync(requisicao, context.CancellationToken);
    }
}
```

## Versionamento de Eventos
```csharp
// ❌ ERRADO — nunca modificar evento existente em produção
// ✅ CORRETO — criar V2 como tipo novo
public record PedidoCriadoEventoV2
{
    // Todos os campos da V1 mantidos identicamente
    public required Guid           PedidoId        { get; init; }
    public required Guid           UsuarioId       { get; init; }
    public required decimal        Valor           { get; init; }
    public required string         Moeda           { get; init; }
    public required DateTimeOffset OcorridoEm      { get; init; }
    // Campo novo apenas na V2
    public required string         EnderecoEntrega { get; init; }
    public int Versao { get; init; } = 2;
}
```

## Regras Críticas
- Outbox OBRIGATÓRIO — nunca publicar sem Outbox em operações transacionais
- Dead Letter Queue SEMPRE monitorada — crescimento da DLQ = incidente de produção
- Consumer nunca lança exception para mensagens não retriable — usar `context.Reject()`
- Eventos são fatos imutáveis — sempre V2 para mudanças
- `OcorridoEm` e `Versao` obrigatórios em todos os eventos
- `context.CancellationToken` sempre passado para operações assíncronas
