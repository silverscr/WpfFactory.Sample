# Instrucciones de desarrollo para WpfFactory.Sample

## Plataforma, idioma y estructura

- Usa C# y .NET 10, con WPF como tecnología de presentación y MVVM
  como patrón de presentación.
- Mantén la solución organizada en Domain, Application, Infrastructure
  y Wpf. Los proyectos de pruebas se incorporarán cuando se decida
  el framework de testing.
- Escribe en inglés el código fuente y los nombres de clases, métodos,
  propiedades, interfaces, variables y namespaces. Los textos visibles
  para el usuario pueden estar en español.
- Mantén los nombres y la estructura de directorios consistentes con
  los existentes.
- Usa comentarios solo cuando aporten información que no sea evidente
  a partir del código; no describas simplemente lo que hace una línea.

## Dependencias entre proyectos

- Domain no puede depender de ningún otro proyecto.
- Application puede depender de Domain.
- Infrastructure puede depender de Application y Domain.
- Wpf puede depender de Application e Infrastructure.
- Declara explícitamente las referencias necesarias para expresar
  las dependencias de cada proyecto.
- No cambies la arquitectura ni las referencias entre proyectos sin
  indicarlo previamente. Antes de una modificación arquitectónica
  importante, presenta un plan y espera su aprobación.

## Arquitectura de datos

- Diseña las aplicaciones principalmente para entornos cliente/servidor
  en una red local, con Firebird como base de datos principal.
- Una máquina de la red ejecuta Firebird Server y varios equipos pueden
  ejecutar la aplicación WPF como clientes. La máquina servidor también
  puede ejecutar la aplicación WPF como otro cliente.
- Los clientes se conectan a Firebird Server y no acceden directamente
  al archivo `.fdb`. Prefiere un alias de base de datos configurado en
  el servidor frente a exponer la ruta física del archivo a los clientes.
- Firebird es un detalle de Infrastructure; Domain y Application deben
  permanecer independientes de Firebird.

## Responsabilidades por capa

### Domain

- Representa el modelo, el comportamiento y las reglas de negocio
  cuando existan; no conviertas Domain simplemente en un conjunto de DTOs.
- No incluyas referencias a WPF, EF Core, bases de datos ni detalles
  de infraestructura.
- No dependas de DTOs de Application ni de ViewModels.
- No incluyas atributos ni dependencias de persistencia sin aprobación
  arquitectónica explícita.

### Application

- Contiene los casos de uso y los contratos necesarios para coordinarlos.
- Los casos de uso dependen de abstracciones, no de implementaciones
  de Infrastructure. No introduzcas interfaces innecesarias cuando
  no exista una dependencia que deba invertirse.
- No dependas de WPF. No uses los DTOs de Application como entidades
  de persistencia.
- Diseña los casos de uso y contratos considerando que las operaciones
  pueden implicar acceso de red. Los contratos no exponen tipos del
  proveedor Firebird.
- Permite que las consultas y sus filtros se ejecuten en el servidor;
  no adoptes como patrón cargar tablas completas para filtrarlas en WPF.

### Infrastructure

- Implementa los contratos técnicos definidos por las capas interiores
  cuando corresponda.
- No propagues detalles de persistencia hacia Domain ni ViewModels.

### Wpf

- Contiene las Views y los ViewModels. Ni las Views ni los ViewModels
  acceden directamente a Infrastructure o realizan consultas de base
  de datos; utilizan los casos de uso y contratos apropiados.
- Utiliza data binding y comandos para la interacción del usuario.
- Las Views y su code-behind no contienen lógica de negocio. Mantén
  el code-behind mínimo y limitado al comportamiento estrictamente
  relacionado con la View.
- No utilices service locator ni estado global mutable.

## Implementación

- Mantén habilitados y respeta los nullable reference types en todos
  los proyectos. Evita el operador null-forgiving (`!`) salvo que
  exista una razón justificada.
- Favorece async/await para operaciones de E/S cuando corresponda y
  usa CancellationToken en operaciones asíncronas donde tenga sentido.
- No uses `async void` excepto en manejadores de eventos que lo
  requieran. No bloquees código asíncrono con `.Result`, `.Wait()`
  o equivalentes, ni bloquees el hilo de interfaz con operaciones
  de larga duración.
- Propaga o gestiona los errores de forma explícita; no los ocultes
  ni devuelvas resultados que aparenten éxito ante un fallo. No
  captures `Exception` sin realizar una acción útil.
- Valida los datos en los límites apropiados y respeta las reglas
  del dominio.
- Reutiliza los patrones y componentes existentes cuando sean adecuados.
  Favorece código sencillo y explícito; no crees abstracciones,
  patrones, wrappers o servicios innecesarios para el requisito actual.
- No incluyas secretos ni credenciales en el código o los archivos
  de configuración versionados.

## Paquetes NuGet

- Antes de añadir cualquier paquete NuGet, indica su nombre, el problema
  que resuelve, por qué es necesario y la alternativa sin el paquete,
  si existe. Espera la aprobación del usuario antes de instalarlo.
- Esta regla también se aplica a los frameworks de pruebas.

## Cambios realizados por Copilot

- Limita los cambios al alcance solicitado. No realices refactorizaciones
  no solicitadas durante la implementación de una funcionalidad.
- No elimines ni sustituyas código existente sin explicar previamente
  el motivo cuando el cambio sea significativo.
- Para cambios arquitectónicos o tareas que afecten a varias capas,
  presenta primero un plan.
- Después de realizar cambios, indica qué archivos fueron creados,
  modificados o eliminados.

## Verificación

- Después de una implementación, ejecuta `dotnet restore` cuando hayan
  cambiado dependencias, ejecuta `dotnet build` y ejecuta las pruebas
  correspondientes cuando existan.
- Comunica los errores y warnings. No ignores warnings nuevos: investiga
  su causa y corrígelos cuando estén relacionados con la tarea; comunica
  los que no puedas resolver.
- No declares completada una tarea mientras falle la compilación o las
  pruebas relacionadas con el cambio. Si no es posible verificarlas,
  comunica claramente el bloqueo.

## Control de versiones

- No realices commits, pushes, merges, rebases ni modifiques el historial
  de Git sin una solicitud explícita del usuario.
- No modifiques `.gitignore` sin justificarlo.
- No incluyas `bin/`, `obj/`, secretos, credenciales ni archivos
  generados innecesarios en el repositorio.
