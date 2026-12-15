Comando para fazer Backup do Banco de Dados

docker exec -i AuthDb pg_dump -U admin -d workout_tracker -Fc > ~/Downloads/workout-tracker.dump