# AuroraMic Pro — precios y licenciamiento

AuroraMic es software libre (MIT). **Pro** es una licencia comercial que financia el
desarrollo, los binarios firmados, las actualizaciones y el soporte. No cambia el
código fuente ni exige una cuenta.

## Planes

| | Free | Pro |
|---|---|---|
| Streaming del micrófono | Sí | Sí |
| Micrófono virtual one-click | Sí | Sí |
| Cancelación de ruido WebRTC | Sí | Sí |
| Calidad de red y diagnóstico básico | Sí | Sí |
| Grabación WAV | Solo durante la prueba | Sí, sin límite |
| Exportar diagnóstico para soporte | — | Sí |
| Uso comercial | No | Sí |
| Actualizaciones de la rama 3.x | Sí | Sí |
| Soporte por correo | — | 12 meses |

### Precio sugerido

| Plan | Precio | Incluye |
|---|---|---|
| Pro Personal | **19 € pago único** | 1 usuario, 1 año de actualizaciones |
| Pro Studio | **49 € pago único** | Hasta 5 equipos, 1 año de actualizaciones |
| Soporte prioritario | **29 €/año** | Respuesta en 1 día laborable |

> Precios de referencia para la primera versión comercial. Ajusta los impuestos
> locales (IVA/VAT) y las condiciones de reembolso antes de publicar.

## Cómo funciona la licencia

- La compra genera una clave `AURORAMIC1.<payload>.<firma>` firmada con ECDSA P-256.
- La app verifica la firma y la fecha de expiración **offline**; no hay telemetría
  ni activación por servidor.
- La prueba Pro dura **14 días** desde el primer arranque y se guarda en
  `~/.config/AuroraMic/license.json` (Linux) o el directorio de datos de la app.
- Si el reloj del sistema retrocede más de un día, la prueba se bloquea hasta
  corregir la fecha o activar una licencia.
- No se limita el audio, el micrófono virtual ni la cancelación de ruido: el
  producto gratuito debe ser genuinamente útil.

## Emitir licencias (operador)

La clave privada **nunca** se commitea. Está en `licensing/keys/auroramic-private.pem`
y `.gitignore` la excluye.

```bash
# Construir la herramienta
dotnet build AuroraMic.LicenseTool/AuroraMic.LicenseTool.fsproj -c Release

# Emitir una licencia válida hasta 2027-11-09
dotnet run --project AuroraMic.LicenseTool/AuroraMic.LicenseTool.fsproj -c Release -- \
  sign cliente@example.com pro 2027-11-09

# Verificar una clave
dotnet run --project AuroraMic.LicenseTool/AuroraMic.LicenseTool.fsproj -c Release -- \
  verify "AURORAMIC1...."
```

Para rotar la clave pública, edita `publicKeyPem` en
`AuroraMic.Shared/Licensing.fs` y publica una nueva versión. Las licencias antiguas
dejan de verificar; planifica la rotación con cuidado.

## Operación comercial sugerida

1. Publica la versión Free en GitHub Releases, Microsoft Store, Flathub/AppImage y
   la APK directa.
2. Vende claves desde una página de pago (Stripe/Paddle/Lemon Squeezy) y entrega
   la clave por correo.
3. Ofrece reembolso de 14 días; la prueba ya permite validar el producto.
4. Para empresas, emite una licencia `team` por asiento y conserva el correo de
   compra como comprobante.

## Impuestos y soporte

- Paddle/Lemon Squeezy actúan como merchant of record y gestionan IVA/VAT.
- Si vendes directo, configura Stripe Tax y guarda facturas.
- El soporte Pro debe incluir un correo de contacto y un SLA escrito.
