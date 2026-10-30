"""Link service-owned schemas for existing cross-schema SQL without copying rows."""
import logging

from psycopg import sql

LOG = logging.getLogger("data-sync")


def configure_bridge(local, remote, server, schemas):
    info = remote.info
    options = {"host": info.host, "port": str(info.port), "dbname": info.dbname,
               "connect_timeout": "5", "application_name": "fhub-cross-db",
               "sslmode": info.get_parameters().get("sslmode", "disable")}
    with local.transaction():
        local.execute("SELECT pg_advisory_xact_lock(73102103)")
        local.execute("CREATE EXTENSION IF NOT EXISTS postgres_fdw")
        exists = local.execute("SELECT srvoptions FROM pg_foreign_server WHERE srvname=%s", (server,)).fetchone()
        if not exists:
            local.execute(sql.SQL("CREATE SERVER {} FOREIGN DATA WRAPPER postgres_fdw OPTIONS ({})").format(
                sql.Identifier(server), sql.SQL(", ").join(
                    sql.SQL("{} {}").format(sql.Identifier(k), sql.Literal(v)) for k, v in options.items())))
        else:
            previous = dict(item.split("=", 1) for item in exists[0] or [])
            changes = [sql.SQL("{} {} {}").format(
                sql.SQL("SET" if key in previous else "ADD"), sql.Identifier(key), sql.Literal(value))
                for key, value in options.items() if previous.get(key) != value]
            if changes:
                local.execute(sql.SQL("ALTER SERVER {} OPTIONS ({})").format(
                    sql.Identifier(server), sql.SQL(", ").join(changes)))
        # Mapping is only for the existing service DB login, never PUBLIC.
        mapping = local.execute('''SELECT m.umoptions FROM pg_user_mapping m
            JOIN pg_foreign_server s ON s.oid=m.umserver
            WHERE s.srvname=%s AND m.umuser=(SELECT oid FROM pg_roles WHERE rolname=current_user)''',
            (server,)).fetchone()
        # Password is passed directly to SQL composition; it is never logged.
        credentials = {"user": info.user, "password": info.password}
        if mapping:
            previous = dict(item.split("=", 1) for item in mapping[0] or [])
            changes = [sql.SQL("{} {} {}").format(
                sql.SQL("SET" if k in previous else "ADD"), sql.Identifier(k), sql.Literal(v))
                for k, v in credentials.items() if previous.get(k) != v]
            if changes:
                local.execute(sql.SQL("ALTER USER MAPPING FOR CURRENT_USER SERVER {} OPTIONS ({})").format(
                    sql.Identifier(server), sql.SQL(", ").join(changes)))
        else:
            local.execute(sql.SQL("CREATE USER MAPPING FOR CURRENT_USER SERVER {} OPTIONS ({})").format(
                sql.Identifier(server), sql.SQL(", ").join(
                    sql.SQL("{} {}").format(sql.Identifier(k), sql.Literal(v)) for k, v in credentials.items())))
        for schema in schemas:
            remote_tables = [r[0] for r in remote.execute('''
                SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname=%s AND c.relkind IN ('r','p')
                AND left(c.relname, 2) <> '__' ORDER BY c.relname''', (schema,))]
            if not remote_tables:
                raise RuntimeError(f"owned schema {schema} has no tables on remote DB")
            local.execute(sql.SQL("CREATE SCHEMA IF NOT EXISTS {}").format(sql.Identifier(schema)))
            local_tables = dict(local.execute('''
                SELECT c.relname, s.srvname FROM pg_class c
                JOIN pg_namespace n ON n.oid=c.relnamespace
                LEFT JOIN pg_foreign_table f ON f.ftrelid=c.oid
                LEFT JOIN pg_foreign_server s ON s.oid=f.ftserver
                WHERE n.nspname=%s AND c.relkind IN ('r','p','v','m','f')''', (schema,)))
            conflicts = [t for t in remote_tables if t in local_tables and local_tables[t] != server]
            if conflicts:
                raise RuntimeError(f"refusing to replace local tables in {schema}: {conflicts}")
            missing = [t for t in remote_tables if t not in local_tables]
            if missing:
                local.execute(sql.SQL("IMPORT FOREIGN SCHEMA {} LIMIT TO ({}) FROM SERVER {} INTO {}").format(
                    sql.Identifier(schema), sql.SQL(", ").join(map(sql.Identifier, missing)),
                    sql.Identifier(server), sql.Identifier(schema)))
            # Additions/type changes on the owner must be reflected after each deploy.
            # Never drop metadata columns implicitly: dependent queries need a migration.
            for table in remote_tables:
                def columns(connection):
                    return dict(connection.execute('''SELECT a.attname, format_type(a.atttypid, a.atttypmod)
                        FROM pg_attribute a JOIN pg_class c ON c.oid=a.attrelid
                        JOIN pg_namespace n ON n.oid=c.relnamespace
                        WHERE n.nspname=%s AND c.relname=%s AND a.attnum>0 AND NOT a.attisdropped
                        ORDER BY a.attnum''', (schema, table)))
                owner_columns, linked_columns = columns(remote), columns(local)
                removed = linked_columns.keys() - owner_columns.keys()
                if removed:
                    raise RuntimeError(f"explicit foreign-column migration required: {schema}.{table} {sorted(removed)}")
                for column, data_type in owner_columns.items():
                    if column not in linked_columns:
                        local.execute(sql.SQL("ALTER FOREIGN TABLE {}.{} ADD COLUMN {} {}").format(
                            sql.Identifier(schema), sql.Identifier(table), sql.Identifier(column), sql.SQL(data_type)))
                    elif linked_columns[column] != data_type:
                        local.execute(sql.SQL("ALTER FOREIGN TABLE {}.{} ALTER COLUMN {} TYPE {}").format(
                            sql.Identifier(schema), sql.Identifier(table), sql.Identifier(column), sql.SQL(data_type)))
            LOG.info("cross-DB schema=%s linked_tables=%d added=%d", schema, len(remote_tables), len(missing))
