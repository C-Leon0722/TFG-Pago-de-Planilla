# ?? GUÍA DE PERSONALIZACIÓN VISUAL

## Sistema de Gestión de Nómina y Personal - TFG

**Objetivo**: Documentar dónde cambiar aspectos visuales como colores, logo, nombre del sitio, etc.

---

## ?? TABLA DE CONTENIDOS

1. [Configuración Global](#configuración-global)
2. [Colores y Tema](#colores-y-tema)
3. [Logo y Branding](#logo-y-branding)
4. [Tipografía](#tipografía)
5. [Layout y Espaciado](#layout-y-espaciado)
6. [Componentes Específicos](#componentes-específicos)
7. [Variables CSS](#variables-css)
8. [Iconos](#iconos)

---

## ?? CONFIGURACIÓN GLOBAL

### **1. Nombre del Sistema**

**Ubicación 1:** Navbar Principal
```
Archivo: FrontendTFG/Layout/MainLayout.razor
Línea: ~15
```

**Antes:**
```html
<a class="navbar-brand" href="/">
    TFG - Nómina y Personal
</a>
```

**Después:**
```html
<a class="navbar-brand" href="/">
    Mi Empresa - Sistema de RH
</a>
```

---

**Ubicación 2:** Título de Página del Navegador
```
Archivo: FrontendTFG/wwwroot/index.html
Línea: ~10
```

**Antes:**
```html
<title>TFG - Sistema de Nómina y Personal</title>
```

**Después:**
```html
<title>Mi Empresa - Gestión de Recursos Humanos</title>
```

---

**Ubicación 3:** Página de Login (Encabezado)
```
Archivo: FrontendTFG/Pages/Login.razor
Línea: ~30
```

**Antes:**
```html
<h1 class="mb-4">Sistema de Nómina</h1>
```

**Después:**
```html
<h1 class="mb-4">Bienvenido a Mi Empresa</h1>
```

---

## ?? COLORES Y TEMA

### **1. Color Primario (Azul)**

**Ubicación:** Variables CSS Globales
```
Archivo: FrontendTFG/wwwroot/css/app.css
Línea: ~5
```

**Antes:**
```css
:root {
    --bs-primary: #0d6efd;
    --bs-primary-rgb: 13, 110, 253;
}
```

**Después (Rojo):**
```css
:root {
    --bs-primary: #dc3545;
    --bs-primary-rgb: 220, 53, 69;
}
```

---

### **2. Color Secundario (Gris)**

**Ubicación:** Mismo archivo (app.css)

**Antes:**
```css
--bs-secondary: #6c757d;
--bs-secondary-rgb: 108, 117, 125;
```

**Después (Verde):**
```css
--bs-secondary: #198754;
--bs-secondary-rgb: 25, 135, 84;
```

---

### **3. Paleta Completa Bootstrap**

**Ubicación:** FrontendTFG/wwwroot/css/app.css (líneas 5-40)

**Variables disponibles para cambiar:**
```css
--bs-primary       /* Color principal (botones, links) */
--bs-secondary     /* Color secundario */
--bs-success       /* Verde (aprobado) */
--bs-danger        /* Rojo (rechazado, error) */
--bs-warning       /* Naranja (pendiente, advertencia) */
--bs-info          /* Azul claro (información) */
--bs-light         /* Blanco/Gris muy claro */
--bs-dark          /* Negro/Gris muy oscuro */
```

---

### **4. Colores por Estado**

**Ubicación:** FrontendTFG/Pages/Shared/Notificaciones.razor (línea ~80)

```csharp
private string GetStatusColor(string status) => status switch
{
    "APPROVED" => "bg-success",      // Verde - Cambiar a: "bg-primary"
    "REJECTED" => "bg-danger",       // Rojo - Cambiar a: "bg-warning"
    "PENDING" => "bg-warning",       // Naranja - Cambiar a: "bg-info"
    _ => "bg-secondary"
};
```

---

## ?? LOGO Y BRANDING

### **1. Logo del Navbar**

**Ubicación:** FrontendTFG/Layout/MainLayout.razor (línea ~10)

**Antes:**
```html
<img src="images/logo.png" height="40" alt="Logo" class="me-2" />
```

**Después (cambiar ruta):**
```html
<img src="images/mi_empresa_logo.png" height="50" alt="Logo de Mi Empresa" class="me-2" />
```

**Instrucciones:**
1. Crear carpeta: `FrontendTFG/wwwroot/images/`
2. Copiar archivo de logo: `mi_empresa_logo.png`
3. Actualizar referencia en HTML

---

### **2. Favicon (Ícono Pestaña)**

**Ubicación:** FrontendTFG/wwwroot/index.html (línea ~15)

**Antes:**
```html
<link rel="icon" type="image/png" href="favicon.png">
```

**Instrucciones:**
1. Crear archivo: `FrontendTFG/wwwroot/favicon.ico`
2. Usar herramienta online para convertir PNG ? ICO
3. El archivo debe estar en la carpeta raíz de wwwroot

---

### **3. Imagen de Fondo Login**

**Ubicación:** FrontendTFG/Pages/Login.razor (línea ~5)

**Antes:**
```html
<div style="background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);">
```

**Después:**
```html
<div style="background: linear-gradient(135deg, #1e3c72 0%, #2a5298 100%); 
            background-image: url('images/background-login.jpg');
            background-size: cover;
            background-position: center;">
```

**Instrucciones:**
1. Agregar imagen: `FrontendTFG/wwwroot/images/background-login.jpg`
2. Ajustar opacidad si es necesario con `rgba`

---

## ?? TIPOGRAFÍA

### **1. Fuente Principal**

**Ubicación:** FrontendTFG/wwwroot/css/app.css (línea ~50)

**Antes:**
```css
body {
    font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
}
```

**Después (Roboto):**
```css
@import url('https://fonts.googleapis.com/css2?family=Roboto:wght@300;400;500;700&display=swap');

body {
    font-family: 'Roboto', sans-serif;
}
```

---

### **2. Tamaño de Encabezados**

**Ubicación:** FrontendTFG/wwwroot/css/app.css (línea ~60)

**Cambiar:**
```css
h1 { font-size: 2.5rem; }      /* Aumentar/disminuir */
h2 { font-size: 2rem; }
h3 { font-size: 1.75rem; }
```

---

## ?? LAYOUT Y ESPACIADO

### **1. Ancho Máximo de Contenedor**

**Ubicación:** FrontendTFG/Layout/MainLayout.razor (línea ~20)

**Antes:**
```html
<div class="container-fluid py-3">
```

**Después (limitar ancho):**
```html
<div class="container-fluid py-3" style="max-width: 1400px; margin: 0 auto;">
```

---

### **2. Padding/Margin de Páginas**

**Ubicación:** Cada página (ej: FrontendTFG/Pages/Dashboard.razor)

**Cambiar:**
```html
<div class="container-fluid py-3">  <!-- py-3 = padding vertical -->
```

**Opciones:**
- `py-1` = pequeño
- `py-3` = medio (actual)
- `py-5` = grande

---

## ?? COMPONENTES ESPECÍFICOS

### **1. Botón Primario**

**Ubicación:** Todos los archivos `.razor`

**Antes:**
```html
<button class="btn btn-primary">Acción</button>
```

**Después (cambiar clase):**
```html
<button class="btn btn-success">Acción</button>
```

**Clases disponibles:**
- `btn-primary` - Azul (predeterminado)
- `btn-secondary` - Gris
- `btn-success` - Verde
- `btn-danger` - Rojo
- `btn-warning` - Naranja
- `btn-info` - Azul claro
- `btn-light` - Blanco
- `btn-dark` - Negro

---

### **2. Badges (Etiquetas de Estado)**

**Ubicación:** FrontendTFG/Pages/RRHH/Seguridad.razor (línea ~30)

**Antes:**
```html
<span class="badge bg-success">Activa</span>
<span class="badge bg-danger">Inactiva</span>
```

**Después:**
```html
<span class="badge bg-primary">Activa</span>
<span class="badge bg-secondary">Inactiva</span>
```

---

### **3. Cards (Tarjetas)**

**Ubicación:** Todos los módulos

**Personalizar:**
```html
<div class="card" style="border: 2px solid #0d6efd; box-shadow: 0 4px 6px rgba(0,0,0,0.1);">
    <div class="card-header bg-primary text-white">
        Título
    </div>
    <div class="card-body">
        Contenido
    </div>
</div>
```

---

### **4. Navbar Superior**

**Ubicación:** FrontendTFG/Layout/MainLayout.razor (línea ~5)

**Cambiar clase:**
```html
<nav class="navbar navbar-expand-lg navbar-dark bg-primary">  <!-- bg-primary = color azul -->
```

**Opciones:**
- `navbar-dark` - Texto blanco
- `navbar-light` - Texto negro
- `bg-primary` - Color de fondo

---

## ?? VARIABLES CSS

### **Crear archivo de variables personalizadas**

**Ubicación:** Crear nuevo archivo
```
FrontendTFG/wwwroot/css/custom-theme.css
```

**Contenido:**
```css
:root {
    /* Colores corporativos */
    --color-primary: #1e3c72;
    --color-secondary: #2a5298;
    --color-accent: #00a8e8;
    
    /* Espaciado */
    --spacing-xs: 0.25rem;
    --spacing-sm: 0.5rem;
    --spacing-md: 1rem;
    --spacing-lg: 2rem;
    --spacing-xl: 3rem;
    
    /* Tipografía */
    --font-primary: 'Roboto', sans-serif;
    --font-size-base: 16px;
    --font-size-lg: 18px;
    --font-size-sm: 14px;
    
    /* Sombras */
    --shadow-sm: 0 2px 4px rgba(0,0,0,0.1);
    --shadow-md: 0 4px 8px rgba(0,0,0,0.15);
    --shadow-lg: 0 8px 16px rgba(0,0,0,0.2);
}
```

**Luego, en index.html:**
```html
<link rel="stylesheet" href="css/custom-theme.css">
<link rel="stylesheet" href="_framework/bootstrap/bootstrap.min.css">
```

---

## ?? ICONOS

### **Cambiar Biblioteca de Iconos**

**Ubicación:** FrontendTFG/Layout/MainLayout.razor (línea ~1)

**Actual:**
```razor
@using Radzen
@using Radzen.Blazor
```

**Para cambiar a Font Awesome (alternativa):**

1. En `index.html`:
```html
<link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0/css/all.min.css">
```

2. En componentes:
```html
<!-- Radzen (actual) -->
<Icon Name="@IconNames.Add" />

<!-- Font Awesome (alternativa) -->
<i class="fas fa-plus"></i>
```

---

## ?? EJEMPLO PRÁCTICO: CAMBIAR TEMA COMPLETO

### **Paso 1: Cambiar Colores Primarios**

```css
/* En FrontendTFG/wwwroot/css/app.css */
:root {
    --bs-primary: #00a86b;        /* Verde corporativo */
    --bs-secondary: #ffd700;      /* Dorado */
    --bs-success: #00a86b;
    --bs-danger: #e63946;
    --bs-warning: #f77f00;
}
```

---

### **Paso 2: Cambiar Logo**

```html
<!-- En FrontendTFG/Layout/MainLayout.razor -->
<img src="images/logo-empresa.png" height="50" alt="Empresa" class="me-2" />
```

---

### **Paso 3: Cambiar Nombre**

```html
<!-- En MainLayout.razor -->
<a class="navbar-brand" href="/">
    ?? RECURSOS HUMANOS PRO
</a>
```

---

### **Paso 4: Cambiar Fondo Login**

```html
<!-- En FrontendTFG/Pages/Login.razor -->
<div style="background: linear-gradient(135deg, #00a86b 0%, #ffd700 100%);
            height: 100vh;">
    <!-- Contenido login -->
</div>
```

---

### **Paso 5: Actualizar Mensaje Bienvenida**

```html
<!-- En Login.razor -->
<h1 class="mb-4 text-white">Bienvenido a EMPRESA 2024</h1>
<p class="text-muted">Gestión integral de Recursos Humanos</p>
```

---

## ?? GUÍA RÁPIDA DE UBICACIONES

| Elemento | Archivo | Línea Aprox |
|----------|---------|-------------|
| Nombre Sistema | MainLayout.razor | 15 |
| Logo Navbar | MainLayout.razor | 10 |
| Colores Primarios | app.css | 5 |
| Fondo Login | Login.razor | 5 |
| Favicon | index.html | 15 |
| Título Navegador | index.html | 10 |
| Variables CSS | custom-theme.css | - |
| Fuentes | app.css | 50 |
| Espaciado | app.css | 60 |

---

## ?? CONSEJOS DE DISEÑO

### **Paletas de Colores Recomendadas**

**Opción 1: Profesional Azul**
```
Primario: #0D47A1 (Azul Oscuro)
Secundario: #1976D2 (Azul)
Acento: #4FC3F7 (Azul Claro)
```

**Opción 2: Moderno Verde**
```
Primario: #00796B (Verde Teal)
Secundario: #26A69A (Verde Claro)
Acento: #00BCD4 (Cyan)
```

**Opción 3: Corporativo Rojo**
```
Primario: #C62828 (Rojo Oscuro)
Secundario: #E53935 (Rojo)
Acento: #EF5350 (Rojo Claro)
```

---

## ?? RESPONSIVE DESIGN

**No cambiar** los breakpoints de Bootstrap ya que afecta responsividad:
```
- xs: < 576px (móvil)
- sm: ? 576px (móvil grande)
- md: ? 768px (tablet)
- lg: ? 992px (desktop)
- xl: ? 1200px (desktop grande)
```

---

## ?? VERIFICAR CAMBIOS

Después de realizar cambios:

1. **Limpiar caché del navegador**
   - F12 ? Application ? Clear Site Data

2. **Recompilecompilación**
   ```bash
   dotnet build
   ```

3. **Actualizar navegador**
   - `Ctrl + Shift + R` (hard refresh)

4. **Verificar todos los navegadores**
   - Chrome, Firefox, Safari, Edge

---

## ?? SCREENSHOTS DE REFERENCIA

Para visualizar cambios sin código:

1. Tomar screenshot actual
2. Abrir en editor (Photoshop, Figma, etc.)
3. Cambiar colores
4. Usar como referencia al implementar

---

## ?? SOLUCIÓN DE PROBLEMAS

| Problema | Solución |
|----------|----------|
| Cambios no se ven | Limpiar caché + Hard refresh |
| Colores incorrectos | Verificar sintaxis hex (#RRGGBB) |
| Logo no carga | Verificar ruta relativa correcta |
| Tipografía rota | Verificar enlace Google Fonts |
| Layout desalineado | Revisar Bootstrap classes |

---

## ? CHECKLIST DE PERSONALIZACIÓN

- [ ] Nombre del sistema actualizado
- [ ] Logo corporativo colocado
- [ ] Colores primarios cambados
- [ ] Favicon actualizado
- [ ] Fondo login personalizado
- [ ] Tipografía cambiada (opcional)
- [ ] Espaciado ajustado
- [ ] Navbar personalizado
- [ ] Cambios verificados en todos los navegadores
- [ ] Responsive design intacto

---

**Guía completada. ¡Lista para personalizar tu aplicación!**

*Nota: Los cambios no requieren recompilación excepto si se modifican archivos .cs o .razor con lógica C#*
