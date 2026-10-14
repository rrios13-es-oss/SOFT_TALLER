using Microsoft.EntityFrameworkCore;
using SOFT_TALLER.Modelos;
namespace SOFT_TALLER.Datos;
public class ContextoTaller(DbContextOptions<ContextoTaller> opciones) : DbContext(opciones) {
    public DbSet<Almacen> Almacenes => Set<Almacen>();
    public DbSet<EntradaBitacora> Bitacora => Set<EntradaBitacora>();
    public DbSet<CategoriaServicio> Categorias => Set<CategoriaServicio>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<DetalleCompra> DetallesCompras => Set<DetalleCompra>();
    public DbSet<DetalleOrden> DetallesOrdenes => Set<DetalleOrden>();
    public DbSet<FuncionSistema> Funciones => Set<FuncionSistema>();
    public DbSet<Insumo> Insumos => Set<Insumo>();
    public DbSet<OrdenTrabajo> Ordenes => Set<OrdenTrabajo>();
    public DbSet<Remolque> Remolques => Set<Remolque>();
    public DbSet<RolUsuario> Roles => Set<RolUsuario>();
    public DbSet<PermisoRol> Permisos => Set<PermisoRol>();
    public DbSet<Semirremolque> Semirremolques => Set<Semirremolque>();
    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Existencia> Existencias => Set<Existencia>();
    public DbSet<Taller> Talleres => Set<Taller>();
    public DbSet<Trabajador> Trabajadores => Set<Trabajador>();
    public DbSet<UsuarioSistema> Usuarios => Set<UsuarioSistema>();
    protected override void OnModelCreating(ModelBuilder modelo) {
        modelo.Entity<Almacen>().HasOne(entidad=>entidad.Taller).WithMany().HasForeignKey(entidad=>entidad.IdentificadorTaller).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<EntradaBitacora>().HasOne(entidad=>entidad.Usuario).WithMany().HasForeignKey(entidad=>entidad.IdentificadorUsuario).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<DetalleCompra>().HasOne(entidad=>entidad.Insumo).WithMany().HasForeignKey(entidad=>entidad.IdentificadorInsumo).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<DetalleCompra>().HasOne(entidad=>entidad.Compra).WithMany().HasForeignKey(entidad=>entidad.IdentificadorCompra).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<DetalleOrden>().HasOne(entidad=>entidad.Orden).WithMany().HasForeignKey(entidad=>entidad.IdentificadorOrden).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<DetalleOrden>().HasOne(entidad=>entidad.Servicio).WithMany().HasForeignKey(entidad=>entidad.IdentificadorServicio).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<OrdenTrabajo>().HasOne(entidad=>entidad.Trabajador).WithMany().HasForeignKey(entidad=>entidad.IdentificadorTrabajador).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<OrdenTrabajo>().HasOne(entidad=>entidad.Insumo).WithMany().HasForeignKey(entidad=>entidad.IdentificadorInsumo).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<OrdenTrabajo>().HasOne(entidad=>entidad.Cliente).WithMany().HasForeignKey(entidad=>entidad.IdentificadorCliente).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<Remolque>().HasOne(entidad=>entidad.Cliente).WithMany().HasForeignKey(entidad=>entidad.IdentificadorCliente).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<PermisoRol>().HasOne(entidad=>entidad.Rol).WithMany().HasForeignKey(entidad=>entidad.IdentificadorRol).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<PermisoRol>().HasOne(entidad=>entidad.Funcion).WithMany().HasForeignKey(entidad=>entidad.IdentificadorFuncion).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<Semirremolque>().HasOne(entidad=>entidad.Remolque).WithMany().HasForeignKey(entidad=>entidad.IdentificadorRemolque).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<Servicio>().HasOne(entidad=>entidad.Categoria).WithMany().HasForeignKey(entidad=>entidad.IdentificadorCategoria).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<Existencia>().HasOne(entidad=>entidad.Almacen).WithMany().HasForeignKey(entidad=>entidad.IdentificadorAlmacen).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<Existencia>().HasOne(entidad=>entidad.Insumo).WithMany().HasForeignKey(entidad=>entidad.IdentificadorInsumo).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<Trabajador>().HasOne(entidad=>entidad.Taller).WithMany().HasForeignKey(entidad=>entidad.IdentificadorTaller).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<UsuarioSistema>().HasOne(entidad=>entidad.Taller).WithMany().HasForeignKey(entidad=>entidad.IdentificadorTaller).OnDelete(DeleteBehavior.NoAction);
        modelo.Entity<UsuarioSistema>().HasOne(entidad=>entidad.Rol).WithMany().HasForeignKey(entidad=>entidad.IdentificadorRol).OnDelete(DeleteBehavior.NoAction);
        foreach(var entidad in modelo.Model.GetEntityTypes()) foreach(var campo in entidad.GetProperties()) if(campo.ClrType==typeof(string)) campo.SetIsUnicode(false);
    }
}