# Arquitetura do Midnight Streets

O protótipo executa uma corrida no Drift Yard com um jogador, três adversários e três voltas. A cena coordena a prova. O mundo movimenta os objetos. O gerenciador da corrida recebe as posições após as colisões e calcula a classificação.

[Como executar](../README.md) · [Como demonstrar e testar](test-plan.md)

## Relações entre as classes

```mermaid
classDiagram
    GameManager --> GameScene : atualiza e desenha
    GameManager *-- AssetManager
    TestScene --> AssetManager : carrega texturas
    GameScene <|-- TestScene
    TestScene *-- GameWorld
    TestScene *-- Track
    TestScene *-- RaceManager
    TestScene *-- CameraController
    TestScene *-- OpponentDriver
    GameWorld o-- GameObject
    GameObject <|-- TestCar
    GameWorld --> CollisionSystem : resolve pares
    OpponentDriver --> TestCar : fornece comandos
    TestCar --> VehiclePhysics : calcula movimento
    TestCar --> CollisionSystem : resolve paredes
    TestCar --> VehicleRenderer : desenha
    VehicleRenderer --> VehicleSprite
    RaceManager --> Track
    RaceManager *-- RaceProgress
    RaceManager --> RaceResult : registra chegada
```

O diagrama mostra as relações principais. As setas com triângulo apontam para as classes abstratas. A mesma instância de cada carro serve à pilotagem, à simulação e ao desenho.

## Da entrada à tela

1. [Program](../src/MidnightStreets/Program.cs) cria a [TestScene](../src/MidnightStreets/Scenes/TestScene.cs). O [GameManager](../src/MidnightStreets/Core/GameManager.cs) abre a janela de 1280 × 720, limita o delta a 0,1 s e chama `Update` e `Draw` pelo contrato de [GameScene](../src/MidnightStreets/Core/GameScene.cs). O bloco `finally` fecha a janela.
2. A cena lê o teclado uma vez por quadro. Ela acumula o tempo e consome passos de **1/60 s**, conservando a fração restante. Durante os 180 passos da contagem os veículos ficam imóveis. Se o sinal abrir no meio de um quadro, os passos restantes já movimentam os carros.
3. A entrada do jogador e cada [OpponentDriver](../src/MidnightStreets/Racing/OpponentDriver.cs) produzem [VehicleControls](../src/MidnightStreets/Physics/VehicleControls.cs). Cada rival segue pontos da linha central, antecipa curvas e procura espaço para passar. Se ficar preso, tenta dar ré e pode voltar ao último ponto livre. A cena anota as posições **depois** dessa recuperação para evitar que o salto valide um checkpoint.
4. O [GameWorld](../src/MidnightStreets/Core/GameWorld.cs) percorre o vetor de [GameObject](../src/MidnightStreets/Core/GameObject.cs) e atualiza os ativos. Cada [TestCar](../src/MidnightStreets/Vehicles/TestCar.cs) resolve o próprio movimento e as paredes. Depois o mundo resolve os contatos entre carros.
5. O [RaceManager](../src/MidnightStreets/Racing/RaceManager.cs) compara as posições anteriores e corrigidas, atualiza os pilotos e ordena a classificação. A [CameraController](../src/MidnightStreets/Rendering/CameraController.cs) acompanha o jogador com antecipação proporcional à velocidade.
6. A cena desenha pista, objetos, guias opcionais e painel. [TrackRenderer](../src/MidnightStreets/Rendering/TrackRenderer.cs) e [VehicleRenderer](../src/MidnightStreets/Rendering/VehicleRenderer.cs) compartilham a origem da câmera e a escala de 12 px/m. [SpeedDisplay](../src/MidnightStreets/Rendering/SpeedDisplay.cs) converte as velocidades para a interface.

### Coleções e polimorfismo

`GameObject` fornece posição, ângulo, estado ativo e os métodos abstratos `Update` e `Draw`. O mundo chama esses métodos sem escolher o tipo concreto de cada objeto. Para as colisões entre veículos, ele separa uma vez os carros com `OfType<TestCar>()` e expõe a sequência como `ReadOnlySpan<TestCar>`. A composição do grid é fixa durante a prova.

A vaga zero identifica o jogador. Cada `Rival` associa um carro a um controlador. Os quatro usam a mesma classe e as mesmas regras físicas. Um rival que termina sai da simulação por `LeaveTrack()`, preservando o índice e o tempo na classificação. O reinício reativa os carros nas vagas originais.

## Sprites na corrida

Depois de abrir a janela, `GameManager` cria o [AssetManager](../src/MidnightStreets/Rendering/AssetManager.cs) e chama `TestScene.LoadAssets` uma vez. O gerenciador guarda cada textura pelo caminho relativo a `assets/`, usa filtragem por ponto para preservar a pixel art e libera as texturas antes de fechar a janela. O reinício com R conserva os recursos.

A cena consulta a [ficha de série](../src/MidnightStreets/Vehicles/StockSheet.cs) pelo identificador do carro. A ordem do grid é `hatch_03` (jogador), `coupe_01`, `hatch_02` e `hatch_01`. A posição de cada piloto na tabela muda durante a prova. O índice da vaga mantém a miniatura associada ao piloto certo, inclusive no resultado.

Cada [VehicleSprite](../src/MidnightStreets/Rendering/VehicleRenderer.cs) representa um PNG de 64 × 128 px com a frente para cima. O desenho acrescenta 90° ao ângulo da simulação e escala a imagem e o pivô (32, 64) juntos. O comprimento opaco de 122 px representa 4 m, ou 48 px na pista. A escala é `48 / 122`. Os espelhos e a sombra são detalhes visuais. As dimensões físicas continuam em `TestCar.SizeMeters`.

Se faltar um PNG ou a textura falhar, a cena registra o problema no terminal e desenha aquele carro com a geometria original. Se a ficha inteira falhar, o mesmo recurso vale para o grid completo. O jogo procura os arquivos ao lado do executável, independentemente da pasta de execução.

## Movimento e colisões

A simulação usa `float` e `Vector2`, posições em metros, velocidades em m/s e ângulos em radianos. O eixo X cresce para a direita e Y para baixo. Com ângulo zero, a frente aponta para a direita. O desenho calcula `centro em pixels = origem + posição em metros × escala`.

- **Tração e direção.** [VehiclePhysics](../src/MidnightStreets/Physics/VehiclePhysics.cs) divide o tempo em intervalos de até 1/120 s. A distância é integrada usando a velocidade média durante a aceleração e a velocidade constante pelo tempo restante. Ao inverter o pedal, só o tempo que sobra após a parada acelera no sentido oposto. O sinal da distância inverte o giro em ré.
- **Drift.** O produto escalar projeta a direção do movimento no eixo lateral da carroceria. O fator `exp(−aderência × Δt)` reduz a parcela lateral. O freio de mão diminui a aderência gradualmente em velocidade. Ao soltá-lo, a direção do movimento volta a acompanhar a frente do carro.
- **Contato.** [OrientedBox](../src/MidnightStreets/Physics/OrientedBox.cs) representa a carroceria de 4 × 1,8 m. [CollisionSystem](../src/MidnightStreets/Physics/CollisionSystem.cs) projeta as formas nos eixos das caixas ou na normal da [Wall](../src/MidnightStreets/Physics/Wall.cs). Se algum eixo separar as projeções, há espaço livre. Em contato, a correção retira a penetração. A parede remove a velocidade que entra nela e permite deslizar. Dois carros de mesma massa dividem o impulso normal.
- **Impacto em velocidade.** A 24 m/s o carro percorreria 0,40 m por passo de corrida. Com paredes, o limite de referência de 1/8 da largura leva a duas verificações de 0,20 m nesse caso. As velocidades de série da prévia ainda precisam de novos testes de colisão e de balanceamento antes de entrar na física.

## Voltas e classificação

[Track](../src/MidnightStreets/Racing/Track.cs) gera os dois contornos, 216 segmentos de parede, as vagas, os pontos dos adversários, a largada e oito checkpoints. As listas de pontos centrais dividem a pista em nove trechos entre as passagens obrigatórias.

| Fase | Regra de transição |
| --- | --- |
| `Ready` | Enter, W ou ↑ inicia a contagem. |
| `Countdown` | Após três segundos de simulação, começa `Racing`. |
| `Racing` | A terceira volta válida do jogador leva a `Finished`. |
| `Aborted` | Backspace durante a contagem ou a corrida interrompe a prova sem resultado. |
| `Finished` | A classificação fica congelada. R volta a `Ready` a partir de qualquer fase. |

[RaceProgress](../src/MidnightStreets/Racing/RaceProgress.cs) registra o progresso de cada piloto. A primeira travessia da largada habilita a sequência. [Checkpoint](../src/MidnightStreets/Racing/Checkpoint.cs) testa o cruzamento dentro dos extremos da linha e na direção correta. O deslocamento também precisa apontar para a frente do carro. Uma nova passagem válida pela largada com sequência incompleta descarta os checkpoints daquela tentativa.

[RaceStanding e RaceResult](../src/MidnightStreets/Racing/RaceResult.cs) representam a classificação e o resultado. Quem já chegou é ordenado pelo tempo desde o sinal verde, incluindo a fração do último passo até cruzar a faixa. Entre os demais, valem as voltas, os checkpoints e a distância projetada na linha central do trecho válido. A vaga desempata. A chegada do jogador gera uma única cópia de leitura da tabela depois de processar todos os pilotos daquele passo.

## Classes previstas para as próximas entregas

Os nomes abaixo identificam responsabilidades previstas na proposta. A equipe deve confirmar com o professor se o mapa e as implementações atuais atendem ao nível de estrutura exigido no primeiro trimestre.

| Área | Base atual | Evolução prevista |
| --- | --- | --- |
| Cenas | `GameManager`, `GameScene` e `TestScene` executam uma única prova e desenham o resultado. | `RaceScene`, `GarageScene`, `MenuScene` e `ResultScene` para navegação entre telas. |
| Veículos | `TestCar` recebe os comandos do teclado ou de um `OpponentDriver`. | `Vehicle` e `VehicleStats` para o catálogo. `PlayerCar` e `OpponentCar` são opções se surgirem comportamentos distintos. |
| Arte e áudio | A corrida e a [prévia](../tests/MidnightStreets.Checks/AssetPreview.cs) usam `AssetManager` e `VehicleSprite`. A prévia reproduz um áudio por vez. | `VehicleAppearance` para pintura e peças, `AudioManager` para sons e volume. |
| Garagem e campanha | A prova produz um resultado em memória. | `PlayerProfile`, `Shop`, `Upgrade` e `Championship` para saldo, compras, melhorias, pontos e desbloqueios. |
| Persistência | R restaura o grid e limpa o resultado atual. | `SaveManager` e `Leaderboard` para recuperar perfil, peças e ranking local. |
