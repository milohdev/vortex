
### Despliegue en AWS con capa gratuita

Siendo directo: no se compliquen con ECS, Fargate ni Kubernetes. Con $100 y 10 horas, esto es lo que funciona:

**Opción que recomiendo → EC2 simple**

- Una instancia `t2.micro` o `t3.small` (si necesitan más RAM) con Ubuntu
- Instalan Docker y Docker Compose en la instancia
- Suben el código, hacen `docker-compose up --build` y listo
- PostgreSQL y Redis corren como contenedores dentro del mismo Compose
- Costo estimado: ~$3-5 por el día de la hackatón

**¿Por qué no RDS o ElastiCache?** Porque configurarlos les come 1-2 horas entre security groups, subnets y connection strings. PostgreSQL y Redis en Docker funcionan perfecto para una demo. No están construyendo producción, están ganando una hackatón.

**Lo que sí necesitan configurar en AWS:**

- Security Group: abrir puertos 80/443 (API), 22 (SSH) y el puerto de la API (ej. 5000/8080)
- Elastic IP para tener una IP fija y que Flutter apunte ahí
- Eso es todo

---

### División de trabajo por persona y por hora

#### Asignación de roles

|Persona|Rol|Foco|
|---|---|---|
|**Backend 1 (B1)**|Lead Backend|Auth + Multitenancy + Middleware core|
|**Backend 2 (B2)**|Operaciones|Cuentas + Operaciones financieras + Multimoneda|
|**Backend 3 (B3)**|Infra + Transversal|Docker, Idempotencia, Historial, Audit log|
|**Analista 1 (A1)**|Flutter Lead|App completa|
|**Analista 2 (A2)**|Flutter + DevOps|Ayuda en Flutter + maneja el deploy en AWS|

---

#### Cronograma hora por hora

##### HORA 0–1: Setup (todos juntos)

**B1 + B2 + B3 juntos:**

- Crear solución .NET (`dotnet new webapi`), estructura de carpetas, proyecto compartido en Git
- Definir la estructura estándar de respuesta API (success/error envelope)
- Crear el `docker-compose.yml` con ASP.NET + PostgreSQL + Redis
- Correr migraciones iniciales vacías para validar que la conexión funciona

**A1:**

- Crear proyecto Flutter, configurar navegación base, instalar dependencias (`dio`, `flutter_secure_storage`, `local_auth`)

**A2:**

- Lanzar instancia EC2 en AWS, instalar Docker + Docker Compose, configurar Security Group, obtener IP elástica
- Compartir la IP al equipo para que Flutter apunte ahí desde el inicio

**Entregable de hora 1:** todos hacen `docker-compose up` y ven la API respondiendo en `/api/v1/health`. A2 tiene la instancia EC2 lista.

---

##### HORA 1–3: Fundamentos (trabajo paralelo)

**B1 — Auth + Multitenancy:**

- Modelo `Tenant` con campos: Id, Name, Slug, MaxTransactionLimit, CommissionType (fijo/porcentual), CommissionValue, MainCurrency, ExchangeRates (JSONB), WebhookUrl
- Modelo `User` con campos: Id, TenantId, Email, PasswordHash, Role (enum: Admin/Client)
- Endpoint POST `/api/v1/tenants` (crear tenant)
- Endpoint POST `/api/v1/auth/login` → devuelve JWT con claims `tenant_id`, `user_id`, `role`
- Middleware `TenantResolutionMiddleware`: extrae `tenant_id` del JWT, lo pone en el HttpContext
- Filtro global en EF Core: `.HasQueryFilter(x => x.TenantId == currentTenantId)` en todas las entidades

**B2 — Cuentas:**

- Modelo `Account`: Id, AccountNumber (único), UserId, TenantId, Balance (decimal), Currency, Status (Active/Inactive), CreatedAt
- POST `/api/v1/accounts` (admin crea cuenta para un cliente)
- GET `/api/v1/accounts` (cliente ve solo sus cuentas)
- DELETE `/api/v1/accounts/{id}` (soft delete → cambia estado a Inactive)
- Validación: rechazar cualquier operación si la cuenta está Inactive

**B3 — Infraestructura transversal:**

- Middleware `IdempotencyMiddleware`: lee header `Idempotency-Key`, busca en Redis, si existe retorna respuesta cacheada, si no marca como "en proceso" y continúa
- Middleware `CorrelationIdMiddleware`: lee o genera `X-Correlation-ID`, lo inyecta en logs (Serilog), lo devuelve en response headers
- Modelo `Transaction`: Id, TenantId, Type (Deposit/Withdrawal/Transfer), OriginalAmount, ConvertedAmount, ExchangeRate, Commission, SourceAccountId, DestinationAccountId, Timestamp, Status, IdempotencyKey
- Configurar Serilog con correlationId en cada log

**A1 — Flutter:**

- Pantalla de Login: campo para tenant slug + email + password
- Servicio HTTP con `dio`: configurar base URL (IP de AWS), interceptor para adjuntar JWT, interceptor para generar X-Correlation-ID
- Almacenar JWT en `flutter_secure_storage`
- Pantalla Dashboard: listar cuentas con saldos (GET `/api/v1/accounts`)

**A2 — AWS + apoyo Flutter:**

- Hacer primer deploy del backend en EC2 (clonar repo, `docker-compose up`)
- Configurar un script de deploy rápido (pull + rebuild)
- Ayudar a A1 con las pantallas de Flutter cuando el deploy esté estable

**Entregable de hora 3:** Login funciona end-to-end (Flutter → API → JWT). Dos tenants creados con seeders. Se puede demostrar que tenant A no ve datos de tenant B.

---

##### HORA 3–5: Operaciones financieras (la carne del sistema)

**B1:**

- Endpoint POST `/api/v1/accounts/{id}/deposit` — validar cuenta activa, monto positivo, límite del tenant, acreditar
- Endpoint POST `/api/v1/accounts/{id}/withdraw` — validar cuenta activa, monto positivo, saldo suficiente, límite del tenant, debitar
- Autorización por rol: solo el titular de la cuenta o admin

**B2:**

- Endpoint POST `/api/v1/transfers` — la pieza más crítica:
    - Validar ambas cuentas activas y del mismo tenant
    - Verificar fondos suficientes
    - Calcular comisión según config del tenant
    - Si monedas distintas → buscar tasa en `ExchangeRates` del tenant → convertir
    - Ejecutar débito + crédito en una transacción de base de datos (`BEGIN...COMMIT`)
    - Registrar en tabla `Transaction` con todos los campos
- Esto es lo más complejo. B2 debe enfocarse solo aquí.

**B3:**

- Probar idempotencia end-to-end: hacer POST de transferencia, guardar en Redis, repetir con misma key → debe retornar misma respuesta sin doble débito
- Probar caso de conflicto concurrente (409)
- Endpoint GET `/api/v1/transactions` con paginación (limit/offset) y filtros por tipo y rango de fechas

**A1:**

- Pantalla de transferencia: seleccionar cuenta origen, escribir número de cuenta destino, monto
- Pantalla de resumen pre-transacción: mostrar desglose (monto, comisión, tasa, monto final)
- Pantalla de confirmación PIN 4 dígitos

**A2:**

- Hacer deploys incrementales cada vez que backend pushee
- Pantalla de depósito y retiro en Flutter

**Entregable de hora 5:** Transferencia funciona end-to-end incluyendo multimoneda y comisión. Idempotencia probada.

---

##### HORA 5–7: Integración completa + features secundarios

**B1:**

- Rate limiting con Redis (por IP en login, por usuario en transacciones)
- Audit log: tabla `AuditLog` (insert only) → registrar cambios de config, creación de usuarios, desactivación de cuentas

**B2:**

- Webhooks: cuando una transferencia se acredita, disparar `HttpClient.PostAsync` al WebhookUrl del tenant en un background task
- Refinar validaciones edge case en transferencias

**B3:**

- Documentación Swagger con Swashbuckle (ya viene casi gratis en ASP.NET, solo agregar anotaciones)
- Seeders completos para la demo: 2 tenants, cada uno con admin + 2 clientes + cuentas en distintas monedas + saldo precargado

**A1:**

- Retry de red: si `dio` recibe timeout o error de conexión, mostrar botón "Reintentar" que use la misma Idempotency-Key
- Historial de transacciones con filtros por tipo

**A2:**

- Badges visuales en historial: iconos/colores para transacciones con comisión o conversión de divisa
- Deploy final estable

---

##### HORA 7–9: Testing de escenarios de demo

**Todo el equipo junto.** Ensayar los 3 escenarios exactos que piden los jueces:

**Escenario 1 — Aislamiento:**

- Login como admin del Tenant A → ver solo datos de A
- Login como admin del Tenant B → ver solo datos de B
- Intentar acceder a un recurso de B con token de A → debe fallar

**Escenario 2 — Idempotencia:**

- Desde Flutter, iniciar transferencia → cortar la conexión (modo avión)
- Reintentar con misma Idempotency-Key → mostrar que el saldo solo se debitó una vez
- Mostrar en la API que la respuesta es idéntica

**Escenario 3 — Multimoneda:**

- Tenant configurado con tasa USD→COP = 4200, comisión 1.5%
- Transferir $100 USD a cuenta en COP
- Mostrar: débito $100 + comisión $1.50, crédito 420,000 COP
- Mostrar el registro de la transacción con todos los campos

---

##### HORA 9–10: Preparar presentación

- Limpiar seeders para que la demo arranque con datos frescos
- Preparar el orden de la demostración
- Tener Postman/Thunder Client listo como respaldo por si Flutter falla
- Verificar que `docker-compose up --build` funcione desde cero