# Apoio após movimento horizontal

- O pouso confirma apoio na superfície selecionada.
- Andar horizontalmente mantém o apoio enquanto há sobreposição positiva
  com essa superfície. Encostar só na borda não conta.
- Após perder essa sobreposição, um salto no mesmo quadro fica no buffer
  aéreo. Isso não altera a posição vertical, a velocidade ou a gravidade.
- Voltar na horizontal não confirma pouso por si só; a detecção de pouso
  continua responsável por reconfirmar apoio.
- Pouso multinível, salto em apoio e duração do buffer não mudam.
