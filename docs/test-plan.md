# Demonstração e testes do Midnight Streets

[Voltar ao projeto](../README.md) · [Consultar a arquitetura](arquitetura.md)

## Preparação

Use o SDK .NET 10 na raiz do repositório. A primeira restauração do Raylib-cs 8.1.0 requer acesso ao NuGet. Os carros, efeitos e sons necessários estão em `assets/`.

```powershell
dotnet build -c Release
dotnet run --project tests/MidnightStreets.Checks -c Release --no-build
dotnet run --project src/MidnightStreets -c Release --no-build
```

O segundo comando executa a suíte sem janela. Uma falha interrompe a execução com uma mensagem e código de saída diferente de zero. O terceiro comando abre o jogo.

## Demonstração no Drift Yard

| Passo | Ação | Resultado esperado |
| --- | --- | --- |
| 1. Largada | Segurar W desde o grid. | Durante 3, 2 e 1 os quatro carros ficam parados. O relógio e a aceleração começam no sinal verde. |
| 2. Guias | Cruzar a largada, pressionar F3 e seguir a curva. | A próxima passagem aparece em rosa, os pontos de orientação em violeta e as paredes em verde. A tabela identifica o jogador pela linha amarela. |
| 3. Pilotagem | Desativar F3. Comparar uma curva com e sem Espaço, em velocidade. Soltar a tecla e endireitar o carro. | O desvio e a barra de perda de aderência aumentam na derrapagem e diminuem na recuperação. A seta ciano indica a direção do movimento. |
| 4. Colisão | Encostar a lateral na parede com F3 ativo. Depois bater de frente, recuar com S e sair do contato. | A caixa retangular acompanha o carro. A lateral pode deslizar e a frente fica contida pela parede. |
| 5. Abandono | Pressionar Backspace durante a prova e depois R. Repetir durante a contagem. | O abandono não gera classificação final. O reinício restaura as quatro vagas, o tempo e os checkpoints. |
| 6. Chegada | Reiniciar, passar pelos oito checkpoints em ordem e cruzar a faixa em cada uma das três voltas. | A chegada do jogador congela a classificação. Quem terminou tem tempo registrado e os demais mostram a volta atual. R permite outra prova. Esc fecha a janela. |

![F3 no início da primeira volta, com as caixas de colisão, os alvos dos rivais e o primeiro checkpoint](images/drift-yard-f3.png)

## Sprites na pista e na classificação

Com suporte gráfico disponível, execute o teste em janela oculta.

```powershell
dotnet run --project tests/MidnightStreets.Checks -c Release --no-build -- --sprites
```

O [teste gráfico](../tests/MidnightStreets.Checks/SpriteChecks.cs) compara os pixels opacos desenhados pelo Raylib com cada PNG rotacionado a 0°, 90°, 180° e 270° em relação à direção inicial da simulação. Ele também confirma que cada caminho reutiliza a mesma textura.

Na corrida, confira com F3 se o hatch amarelo gira em torno do centro da caixa. Deixe os rivais passarem e verifique se as miniaturas acompanham cada piloto na tabela. Reinicie com R e confira se os carros voltam às vagas com os mesmos sprites.

## Prévia dos recursos

Após fechar a corrida, execute a prévia com a mesma configuração de compilação.

```powershell
dotnet run --project tests/MidnightStreets.Checks -c Release --no-build -- --assets
```

1. Alternar as quatro fichas com **U**. Os tempos devem permanecer iguais ao trocar mph e km/h.
2. Usar **A**, **D** e **Espaço** para verificar o centro de rotação. Usar **Tab** para ver a escala na pista. Conferir se a fumaça, as marcas de pneu e as faíscas são legíveis.
3. Com saída de áudio disponível, testar **1** a **6**. Repetir a tecla para parar. Conferir volume e emendas do motor, da derrapagem e da música. Sair com **Esc**.

## Cobertura da suíte

| Arquivo | Verificações |
| --- | --- |
| [CoreChecks.cs](../tests/MidnightStreets.Checks/CoreChecks.cs) | Atualização e desenho polimórficos, objetos inativos, escala, aceleração, resistência, frenagem, ré, desvio e recuperação do drift. |
| [Program.cs](../tests/MidnightStreets.Checks/Program.cs) | Paredes, quinas, filas, carros sobrepostos, recuperação de rivais, atalho, ré na faixa, empate, abandono, reinício e corrida completa. |
| [AssetChecks.cs](../tests/MidnightStreets.Checks/AssetChecks.cs) | Quatro fichas e PNGs, pivôs em quatro orientações, transparência dos efeitos e leitura dos seis WAVs. |

A corrida automática usa um `OpponentDriver` na vaga do jogador. Os quatro carros partem do grid e passam pela mesma física. A verificação exige três voltas, 24 checkpoints e correspondência entre a posição, o tempo e a tabela de chegada. O tempo impresso depende da pilotagem e do balanceamento.

A comparação de drift usa os mesmos comandos durante dois segundos de aceleração e meio segundo de curva a 30, 60 e 120 FPS simulados. Verifica posição, velocidade e ângulo ao final da curva e a recuperação após mais meio segundo em linha reta. A taxa de renderização deve ser medida separadamente na máquina de demonstração.

## Revisão da entrega

- A equipe deve conferir a pilotagem com teclado físico, a legibilidade do painel e a reprodução dos sons no equipamento da apresentação.
- Para a revisão de orientação a objetos, mostrar a chamada de `GameScene.Update`, o percurso dos objetos em `GameWorld` e o uso da mesma física pelo jogador e pelos rivais.
- Confirmar com o professor se a implementação atual e o mapa das classes previstas para as próximas entregas satisfazem a estrutura exigida para o primeiro trimestre. Registrar a avaliação após a apresentação.
