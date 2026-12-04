
flowchart TD
    A["Tela de Login"] --> B["Autenticação"]
    B --> C["Home / Home Treino"]
    C --> D["Selecionar Grupo de Treino"]
    D --> E["Lista de Treinos do Grupo"]
    E --> F["Detalhes do Treino"]
    F --> G["Começar Treino"]
    G --> H["Execução do Treino"]
    H --> I["Detalhe do Exercício"]
    I --> H
    H --> J["Finalizar Treino"]
    C --> K["Menu lateral"]
    K --> L["Cadastros"]
    L --> M["Grupos Musculares"]
    L --> N["Exercícios"]
