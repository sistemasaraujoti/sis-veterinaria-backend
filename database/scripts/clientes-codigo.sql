-- Columna calculada con el codigo visible del cliente (CLI0000003). Postgres la mantiene sola
-- a partir de idcliente; no se puede escribir a mano. Ejecutado el 2026-10-17.
ALTER TABLE clientes
  ADD COLUMN codigo varchar(10)
  GENERATED ALWAYS AS ('CLI' || lpad(idcliente::text, 7, '0')) STORED;
