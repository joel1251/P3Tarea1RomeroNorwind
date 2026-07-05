# Proyecto Northwind (E-Commerce y Gestión de Inventario)

Este proyecto es una aplicación web desarrollada en **ASP.NET Core MVC** que implementa un sistema de comercio electrónico completo apoyado en la base de datos clásica **Northwind**. 

## 🛠️ Tecnologías Usadas
- **Framework:** .NET 10 (`net10.0`)
- **Arquitectura:** MVC (Model-View-Controller)
- **Base de Datos:** PostgreSQL
- **ORM:** Entity Framework Core (Database First) - v10.0.2
- **Seguridad:** ASP.NET Core Identity (Autenticación y Autorización basada en roles)
- **Estado/Memoria:** Session (para el carrito de compras)

## 📋 Requisitos Previos
- .NET 10 SDK instalado.
- Servidor PostgreSQL activo.
- PGAdmin u otra herramienta para gestionar PostgreSQL (opcional).

## ⚙️ Configuración de PostgreSQL y Cadenas de Conexión
La aplicación requiere una cadena de conexión para acceder a la base de datos Northwind.
Por motivos de seguridad, las credenciales reales no deben estar en el código fuente. Se recomienda usar variables de entorno o Secrets de .NET en producción.
Para propósitos locales de desarrollo, configura tu archivo `appsettings.json` o usa User Secrets:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=northwind;Username=tu_usuario;Password=tu_password;"
}
```

## 🚀 Comandos de Inicialización

1. **Restaurar paquetes:**
   ```bash
   dotnet restore
   ```

2. **Aplicar migraciones de Identity (Si es la primera vez):**
   ```bash
   dotnet ef database update -c ApplicationDbContext
   ```

3. **Ejecutar el proyecto:**
   ```bash
   dotnet run
   ```

4. **Publicar en Release:**
   ```bash
   dotnet publish -c Release -o ./publish
   ```

## 👥 Usuarios y Roles de Prueba
El sistema inyecta (seed) automáticamente los siguientes roles y usuarios en el primer inicio:

- **Administrador (Admin):**
  - Email: `admin@northwind.com`
  - Contraseña: `admin123`
  - Permisos: Control total sobre el panel de inventario y monitoreo de compras.
- **Empleado (Employee):**
  - Email: `employee@northwind.com`
  - Contraseña: `employee123`
  - Permisos: Acceso al CRUD básico interno. (Se mantiene la finalidad de gestión de datos crudos).
- **Cliente (Customer):**
  - Email: `customer@northwind.com`
  - Contraseña: `customer123`
  - Permisos: Acceso a la tienda virtual, carrito de compras, checkout y su historial de órdenes.

## 🛒 Explicación del Flujo de Compras
1. **Catálogo:** Un `Customer` accede a `/Store` y ve productos disponibles (stock > 0, Discontinued = 0).
2. **Carrito:** Puede agregar productos, indicando la cantidad (validada contra el stock real). El carrito persiste usando variables de **Session** temporales.
3. **Checkout:** Se confirma la compra, revisando nuevamente los stocks disponibles en la base de datos de manera atómica antes de proceder.
4. **Historial:** El cliente puede revisar todas las compras que ha completado desde su panel "Mis Compras". Se asocia temporalmente al registro de base de datos de Customer 'ALFKI'.

## 📦 Explicación del Inventario
- Es un panel exclusivo para el rol `Admin`.
- Muestra todo el catálogo con clasificaciones rápidas (Bajo Stock <= ReorderLevel, Sin Existencias = 0, Descontinuados).
- Permite incrementar o reducir el stock, registrando la operación y validando que no se asignen valores negativos ni se descuente más de lo disponible.

## 🔄 Transacciones y Validaciones
- **Validaciones:** Se realizan validaciones tanto de cantidades de entrada, coherencia matemática (no valores negativos, ceros) y disponibilidad real de stock.
- **Transacciones (EF Core):** La acción de `Checkout` engloba la creación del `Order`, la creación masiva de los `OrderDetails` y el descuento numérico del inventario `Products` en una **única transacción `IDbContextTransaction`**. Si falla la actualización del stock o hay un error, se hace `Rollback` completo para mantener la integridad de los datos, evitando cobrar sin descontar stock y viceversa.

## 🔍 Consultas LINQ Implementadas
Las consultas están estructuradas de forma evidente a lo largo de los controladores. Algunas de las principales:
- `productsQuery = productsQuery.Where(p => p.UnitsInStock > 0 && p.Discontinued == 0)` (Productos disponibles).
- `.OrderByDescending(p => p.ProductName)` (Ordenamientos dinámicos en la Tienda).
- `.Where(p => p.UnitsInStock > 0 && p.UnitsInStock <= (p.ReorderLevel ?? 10))` (Bajo stock en Admin).
- `.Include(o => o.OrderDetails).ThenInclude(od => od.Product)` (Uniones complejas para el detalle de una compra).

## 📂 Estructura del Proyecto Añadida
- `Controllers/StoreController.cs`: Módulo del cliente.
- `Controllers/AdminInventoryController.cs`: Módulo del administrador.
- `Models/CartViewModel.cs` y `Models/CartItemViewModel.cs`: Modelos en memoria del carrito.
- `Models/SessionExtensions.cs`: Extensor de JSON para las sesiones complejas.

## ✅ Pasos para probar el sistema
1. Inicia sesión como `customer@northwind.com`.
2. Ve a **Tienda**, agrega un par de productos al carrito.
3. Revisa el **Carrito**, actualiza cantidades y da clic en "Proceder al Pago".
4. Confirma la compra. Serás redirigido a tus órdenes donde puedes revisar el recibo.
5. Cierra sesión e ingresa como `admin@northwind.com`.
6. Entra al **Panel de Inventario**, y revisa cómo el stock de los productos que compraste bajó correctamente. 

## 🔗 Repositorio GitHub
[Coloca aquí el enlace a tu repositorio]
