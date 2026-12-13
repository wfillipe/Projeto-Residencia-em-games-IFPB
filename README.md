# A Forja de Milthrill — Mito, Coros de Rocha e Aço

Jogo de aventura, exploração e mineração desenvolvido em Unity como parte do Projeto de Residência em Games do Instituto Federal da Paraíba (IFPB).

## Como jogar

O objetivo é explorar a forja e as cavernas, coletar cristais, melhorar a picareta e avançar até as arenas finais. O progresso segue este ciclo:

1. Saia da forja e entre na primeira caverna.
2. Minere os cristais que possuem o símbolo `!`.
3. Volte ao pilar de melhoria quando tiver a quantidade necessária de cristais.
4. Interaja com o pilar usando `E` para melhorar a picareta.
5. Retorne à saída para liberar a próxima área.
6. Derrote o Verme Corrompido e, depois, o Rival Rubro na arena final.

O botão `Jogar` inicia uma nova partida e reinicia a picareta, os minérios, o ouro e as melhorias compradas.

## Ordem das fases

### Forja e primeira cena

A forja é o ponto de preparação. Nela, o jogador pode sair para explorar, melhorar a picareta no pilar, comprar melhorias na loja e consultar o inventário.

Ao se aproximar de uma saída, uma placa informa o destino disponível. O destino muda conforme o nível da picareta.

### Segunda cena — primeira caverna

Explore a caverna e colete os cristais mineráveis indicados pelo símbolo `!`. Depois, volte à saída para retornar à forja.

Na forja, use os cristais coletados no pilar para liberar a picareta amarela, de nível 2. A configuração atual exige 2 cristais do nível correspondente para essa melhoria.

### Terceira cena — caverna profunda

Com a picareta amarela, entre na caverna profunda e colete os cristais amarelos indicados pelo símbolo `!`. Quando atingir a quantidade necessária, retorne à forja e use o pilar novamente para liberar a picareta ciana, de nível 3.

### Arena do Verme Corrompido

Com a picareta ciana, siga pela saída da forja até a arena do Verme Corrompido.

- Ataque o chefe com a picareta.
- Ao chegar à metade da vida, ele chama reforços.
- O chamado ativa uma animação, um áudio próprio e inimigos adicionais.
- Depois de derrotá-lo, siga pela saída para continuar.

### Arena Final

Na arena final, enfrente o Rival Rubro. Derrotá-lo conclui a campanha e exibe a mensagem de vitória.

## Mineração

- Aproxime-se do minério e ataque na direção dele.
- O símbolo `!` identifica os depósitos que podem ser minerados.
- Cada depósito precisa receber os golpes da picareta até quebrar.
- Quando o depósito quebra, o cristal é contabilizado automaticamente.
- Minérios decorativos, sem mineração ativa, não podem ser coletados e não alteram a contagem.
- Os recursos coletáveis são armazenados separadamente por nível.

Os ataques da picareta funcionam nas quatro direções principais: norte, sul, esquerda e direita. A direção usada é definida pela última direção de movimento do personagem.

## Melhorias da picareta

- Nível 1: picareta inicial.
- Nível 2: picareta amarela.
- Nível 3: picareta ciana.

O nível da picareta define a progressão das fases, atualiza a aparência do equipamento e determina quais depósitos podem ser minerados.

## Loja e melhorias do personagem

O ouro é obtido principalmente ao derrotar inimigos. Na loja da forja, cada melhoria pode ser comprada uma vez:

| Melhoria | Efeito | Preço |
|---|---|---:|
| Rolamento | Libera a esquiva com `Shift` | 4 ouro |
| Dano | Aumenta o dano da picareta em 1 | 5 ouro |
| Velocidade | Aumenta a velocidade de movimento em 20% | 3 ouro |
| Onda de esquiva | Causa dano ao redor ao terminar o rolamento | 4 ouro |
| Fôlego | Recupera 1 vida a cada 3 golpes bem-sucedidos em inimigos | 5 ouro |

A Onda de esquiva depende da compra do Rolamento. A loja só pode ser usada quando o jogador está próximo do ponto de atendimento.

## Combate

O personagem usa a picareta para minerar e atacar inimigos.

- O ataque possui animações e eventos de impacto para as quatro direções.
- Esqueletos perseguem o jogador quando ele entra no alcance de detecção.
- O jogador recebe dano quando permanece dentro da área de ataque do inimigo.
- Inimigos derrotados podem deixar ouro e recuperação de vida.
- O Verme Corrompido possui comportamento de chefe, chamada de reforços e dano de 2 por ataque.
- O Rival Rubro é o adversário da Arena Final.

Se a vida chegar a zero, o personagem executa a animação de morte e a tela de derrota é exibida. É possível reiniciar a fase ou voltar ao menu principal.

## Controles

### Teclado e mouse

| Ação | Controle |
|---|---|
| Mover | `WASD` ou setas direcionais |
| Atacar com a picareta | `Espaço` ou botão esquerdo do mouse |
| Rolamento | `Shift`, após comprar a melhoria |
| Interagir com pilar ou loja | `E` |
| Abrir/fechar inventário | `I` ou `Tab` |
| Pausar/retomar | `Esc` |
| Botões de menu | Clique do mouse |

## Inventário e menus

O inventário mostra o nível da picareta, o progresso para a próxima melhoria, vida, dano, velocidade, ouro, recursos coletáveis e melhorias compradas ou bloqueadas.

O inventário pode ser aberto durante a exploração enquanto o personagem estiver vivo. A tela de pausa permite retomar, reiniciar a fase ou voltar ao menu principal.

Reiniciar a fase atual reinicia a situação da fase, mas mantém a progressão da picareta e os recursos da partida. Para começar uma aventura completamente nova, volte ao menu principal e selecione `Jogar`.

## Sistema de áudio

O projeto possui áudio para música, ambiente, passos, dano e morte do personagem, ataques, impactos e quebra de minério, dano dos inimigos, melhorias, comemoração, botões do menu e vozes do chefe.

Os arquivos estão organizados principalmente em:

- `Assets/Sounds/Ambience`
- `Assets/Sounds/Enemies`
- `Assets/Sounds/Music`
- `Assets/Sounds/Pickaxe`
- `Assets/Sounds/Player`
- `Assets/Sounds/Upgrade`

## Contribuições por participante

### `Wilson Fillipe`

- Estrutura inicial e primeiros testes do projeto.
- Implementação do movimento, combate e animações iniciais do personagem.
- Criação e evolução do sistema de estados dos esqueletos.
- Adição e revisão das cenas, ordenação visual e escuridão das cavernas.
- Implementação da mineração dos três níveis e do ciclo de progressão.
- Criação e evolução dos chefes e das arenas.
- Sistema de ouro, loja e melhorias do personagem.
- Adição de habilidades como rolamento e ataques especiais.
- Ajustes finais de fases, picareta, rolamento e ataques dos chefes.

### `Matheus Willams`

- Adição das três cenas iniciais do jogo.
- Revisão e organização de cenas.
- Trabalho na apresentação visual do menu e sua capa.
- Ajustes relacionados à configuração inicial da segunda cena.
- Implementações gerais registradas nos commits finais da participação.

### `Liriany Macário`

- Configuração da câmera com Cinemachine.
- Implementação de screen shake para o combate.
- Substituição de sprites e animações do chefe.
- Resolução de conflitos de merge envolvendo cenas, combate e animações.
- Restauração e correção da primeira cena após conflitos de integração.
- Ajustes e correções na cena da arena do chefe.

### `Felipe Oliveira Raimundo`

- Implementação dos sons de caminhada e dano do jogador.
- Implementação dos sons da picareta, mineração e quebra de minério.
- Adição de sons para ataque, melhorias, comemoração, menu e derrota.
- Correções e organização do inventário.
- Adição dos áudios do Verme Corrompido e dos sons de ambiente de floresta e caverna.
- Implementação do modelo, das animações e da animação de derrota do anão como personagem principal.
- Organização e documentação do sistema de áudio e do projeto.

### `Guilherme Manoel`

- Criação das concept arts.
- Criação das animações do Anão e Verme de Areia.
- Criação dos sprites.
- Dublador do protagonista e verme.
- Criação da música do menu inicial.

### `Lucas Carvalho`

- Criação das animações de inimigos;
- Criação dos sprites;


## Áudios e recursos produzidos pela equipe

- Guilherme: dublagem e produção das vozes/ações sonoras do protagonista e do Verme de Areia, além da produção da música-tema do menu.
- Felipe: implementação do sistema de áudio, organização dos arquivos e produção das demais implementações e ações sonoras do jogo.
- Fillipe: implemntação da trilha sonora da floresta.


## Tecnologias

- Unity 6.
- C#.
- Unity Input System.
- Unity Animator.
- Unity Physics 2D.
- Unity Audio System.
