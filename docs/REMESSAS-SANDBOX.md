# Remessas no Sandbox

A preparação automática de remessas ainda está pendente de validação no Sandbox do Melhor Envio. Ela não deve ser disparada automaticamente por pagamento nem ser considerada concluída até a homologação do contrato, remetente, permissões OAuth e retorno do provedor.

Enquanto `Shipping__PurchaseEnabled=false`, a compra de etiquetas permanece bloqueada.

Alternativa operacional inicial: emitir as etiquetas manualmente no painel do Melhor Envio, usando os dados do pedido, e registrar o código de rastreio no pedido após a emissão. Essa operação manual é o caminho inicial até a preparação e a emissão automatizadas serem homologadas.
