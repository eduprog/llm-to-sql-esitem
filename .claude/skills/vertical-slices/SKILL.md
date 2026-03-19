---
name: vertical-slices
description: Skill para criar e organizar código usando Vertical Slice Architecture em projetos .NET. Instrui como estruturar features completas (endpoint + command/query + handler + validator + response) em fatias verticais independentes.
triggers:
  - "criar feature"
  - "nova feature"
  - "adicionar endpoint"
  - "implementar caso de uso (servico)"
  - "vertical slice"
---

# Skill: Vertical Slice Architecture

## Princípio

Cada feature é uma fatia vertical independente. Todos os artefatos de uma funcionalidade ficam juntos, não separados por tipo técnico.

## Benefícios

- Coesão alta: tudo relacionado a uma feature está no mesmo lugar
- Acoplamento baixo: features não dependem diretamente umas das outras
- Facilita onboarding: novos devs entendem a feature olhando apenas uma pasta
- Alinhamento com DDD: cada slice representa um contexto de negócio

## Documentação — Padrão Obrigatório

- Documentar o propósito de cada slice e seus artefatos
- Documentar as dependências entre slices (ex: se um endpoint publica um evento consumido por outra slice)
- Documentar decisões de design dentro da slice (ex: por que usar um DTO específico, por que uma validação é necessária)
- Documentar o contrato do endpoint (request/response) e as regras de negócio implementadas

❌ ERRADO — separação por camada técnica Controllers/ UsersController.cs Services/ UserService.cs Repositories/ UserRepository.cs

✅ CORRETO — separação por feature (Vertical Slice) Features/ Users/ CreateUser/ CreateUserRequest.cs CreateUserService.cs CreateUserEndpoint.cs CreateUserValidator.cs CreateUserResponse.cs

## Quando Aplicar

Sempre que criar uma nova funcionalidade de negócio no backend .NET.

## Template de Feature Completa

### Estrutura de pastas a criar:

Sempe fazer uso de pt-BR, como abaixo

Features/
└── {NomeDaFeature}/
├── {UseCase}Requisicao.cs ← ou Consulta.cs
├── {UseCase}Servico.cs
├── {UseCase}Endpoint.cs
├── {UseCase}Validacao.cs
├── {UseCase}Resposta.cs
└── {UseCase}Repositorio.cs

Caso seja pedido explicitamente para usar Ingles ou outra lingua, usar o template abaixo

Features/
└── {FeatureName}/
├── {UseCaseName}Request.cs
├── {UseCaseName}Service.cs
├── {UseCaseName}Endpoint.cs
├── {UseCaseName}Validation.cs
├── {UseCaseName}Response.cs
└── {UseCaseName}Repository.cs

## Checklist por feature

- [ ] Criar `record` para Requisicao/Consulta (imutável, com required properties)
- [ ] Criar Servico implementando `IRequestHandler<TRequest, Result<TResponse>>`
- [ ] Criar Validacao com FluentValidation
- [ ] Criar Endpoint com `IEndpoint` interface, registrar no grupo correto
- [ ] Criar Resposta DTO como `record`
- [ ] Registrar no DI via extension method da feature
- [ ] Adicionar testes: Servico unit test + Endpoint integration test

## Regras da Skill

- Uma feature = uma pasta = um contexto de negócio coeso
- Shared code vai em `Common/` — nunca compartilhar entre features diretamente
- Vertical Slice não significa sem camadas — ainda existe domain, application, infra DENTRO da slice
