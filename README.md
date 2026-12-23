# Midnight Streets

Projeto acadêmico de Engenharia de Software. A proposta é um jogo de corrida arcade 2D com vista superior, pixel art e circuitos urbanos noturnos.

## Executar

Instale o [SDK .NET 10](https://dotnet.microsoft.com/pt-br/download/dotnet/10.0). O primeiro build precisa de acesso ao NuGet para restaurar o [Raylib-cs 8.1.0](https://www.nuget.org/packages/Raylib-cs/8.1.0).

Na raiz do repositório, execute os comandos abaixo.

```powershell
dotnet build
dotnet run --project src/MidnightStreets
```

## Prévia dos carros e do áudio

Para conferir os quatro carros de série, as animações e os sons da A14, execute a prévia no projeto de testes. A corrida principal continua com a física e o visual da A13.

```powershell
dotnet run --project tests/MidnightStreets.Checks -- --assets
```

- **Tab** alterna entre as fichas e o grid do Drift Yard.
- **U** alterna as fichas entre o sistema métrico (km/h, padrão) e o imperial (mph). A escolha vale até fechar a prévia.
- **A** e **D** giram os carros em passos de 90°. **Espaço** inicia ou pausa a rotação contínua.
- **1** toca o motor, **2** a derrapagem, **3** o impacto, **4** a contagem, **5** a largada e **6** a música. Repita a tecla para parar.
- **Esc** fecha a prévia.

Os tempos de aceleração correspondem a 0–60 mph e 0–100 mph. No sistema métrico, os mesmos testes aparecem como 0–96,56 km/h e 0–160,93 km/h. A corrida usa m/s na física e exibe km/h no velocímetro. A escolha da unidade na corrida ficará disponível no futuro menu.

Para executar as verificações da corrida e dos recursos sem abrir a janela, use `dotnet run --project tests/MidnightStreets.Checks`. Consulte também as [fichas de série](assets/cars/stock.json).
