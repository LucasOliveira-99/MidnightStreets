# Midnight Streets

Jogo de corrida arcade 2D com vista superior, desenvolvido em C# e Raylib-cs para a disciplina de Engenharia de Software. No protótipo do primeiro trimestre, você pilota o carro amarelo contra três rivais no circuito noturno Drift Yard.

![Quatro carros saindo da reta de largada do Drift Yard, com a classificação e o painel de pilotagem](docs/images/drift-yard.png)

[Arquitetura do jogo](docs/arquitetura.md) · [Roteiro de demonstração e testes](docs/test-plan.md)

## Executar

Instale o [SDK .NET 10](https://dotnet.microsoft.com/pt-br/download/dotnet/10.0). O primeiro build precisa de acesso ao NuGet para restaurar o [Raylib-cs 8.1.0](https://www.nuget.org/packages/Raylib-cs/8.1.0).

Na raiz do repositório, execute os comandos abaixo.

```powershell
dotnet build
dotnet run --project src/MidnightStreets
```

## Como jogar

Segure **W** para iniciar a contagem e arrancar no sinal verde. Cruze a faixa de largada e passe pelos **oito checkpoints em ordem** antes de voltar à faixa. A prova termina quando você completa três voltas válidas. O tempo conta desde o sinal verde.

| Tecla | Ação |
| --- | --- |
| Enter | Iniciar a contagem sem acelerar |
| W ou ↑ | Acelerar ou iniciar a contagem |
| S ou ↓ | Frear e, mantendo a tecla após parar, engatar a ré |
| A/D ou ←/→ | Virar para a esquerda ou direita |
| Espaço | Puxar o freio de mão para derrapar |
| F3 | Alternar as guias da pista, as caixas de colisão e os dados de pilotagem |
| Backspace | Abandonar durante a contagem ou a corrida |
| R | Recolocar os quatro carros no grid e zerar a prova |
| Esc | Fechar o jogo |

## Prévia dos carros e do áudio

A corrida usa carrocerias geométricas. Os quatro sprites em pixel art, as animações e os sons estão disponíveis em uma prévia separada.

```powershell
dotnet run --project tests/MidnightStreets.Checks -- --assets
```

- **Tab** alterna entre as fichas e o grid do Drift Yard.
- **U** alterna as fichas entre o sistema métrico (km/h, padrão) e o imperial (mph). A escolha vale até fechar a prévia.
- **A** e **D** giram os carros em passos de 90°. **Espaço** inicia ou pausa a rotação contínua.
- **1** toca o motor, **2** a derrapagem, **3** o impacto, **4** a contagem, **5** a largada e **6** a música. Repita a tecla para parar.
- **Esc** fecha a prévia.

Os tempos de aceleração correspondem a 0–60 mph e 0–100 mph. No sistema métrico, os mesmos testes aparecem como 0–96,56 km/h e 0–160,93 km/h. A corrida usa m/s na física e exibe km/h no velocímetro. A escolha da unidade na corrida ficará disponível no futuro menu.

Consulte as [fichas de série](assets/cars/stock.json) para conferir os valores de cada modelo.

## Testes

Execute a suíte sem janela para verificar a física, as colisões, os adversários, uma corrida de três voltas e os arquivos da prévia.

```powershell
dotnet run --project tests/MidnightStreets.Checks
```
