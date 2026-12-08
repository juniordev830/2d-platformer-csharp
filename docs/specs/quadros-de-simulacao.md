# Duração da simulação no console

A CLI aceita `--frames N` para executar de 1 a 600 quadros. Isso permite
observar apenas o começo da queda ou continuar além dos oito quadros padrões.

- Sem argumentos, o console mantém os oito quadros e a saída atual.
- `--help` exibe o uso e sai com código 0 sem simular.
- Argumentos desconhecidos, parâmetros ausentes e valores fora de 1 a 600
  saem com código 2, exibem uso em stderr e não iniciam a simulação.
- Posição inicial, física, salto no quadro 4 e colisões não mudam.
