import { DataSource } from 'typeorm';
import { LevelConfig } from '../entities';

export async function seedLevelConfigs(dataSource: DataSource) {
  const levelConfigRepository = dataSource.getRepository(LevelConfig);

  const levels: Partial<LevelConfig>[] = [
    {
      level_number: 1,
      dish_name: 'Attiéké Poisson',
      city_name: 'Abidjan',
      zone_name: 'Plateau',
      required_ingredients: ['Atieke', 'Poisson', 'Tomate', 'Oignon'],
      market_budget: 100,
      market_rows: 7,
      market_cols: 8,
      kitchen_rows: 6,
      kitchen_cols: 7,
      target_dishes: 3,
      stars_1_threshold: 1000,
      stars_2_threshold: 2000,
      stars_3_threshold: 3000,
      mamie_challenge_type: 'rhythm_easy',
      metadata: {
        description: 'Préparez le plat emblématique d\'Abidjan',
        difficulty: 'easy',
        unlock_message: 'Bienvenue à Abidjan! Apprenez à préparer l\'Attiéké Poisson.',
      },
    },
    {
      level_number: 2,
      dish_name: 'Aloco Banane',
      city_name: 'Abidjan',
      zone_name: 'Adjamé',
      required_ingredients: ['Banane', 'Huile', 'Piment', 'Oignon'],
      market_budget: 120,
      market_rows: 7,
      market_cols: 8,
      kitchen_rows: 6,
      kitchen_cols: 7,
      target_dishes: 4,
      stars_1_threshold: 1500,
      stars_2_threshold: 2500,
      stars_3_threshold: 3500,
      mamie_challenge_type: 'rhythm_easy',
      metadata: {
        description: 'Les bananes frites croustillantes du marché',
        difficulty: 'easy',
        unlock_message: 'Direction Adjamé pour l\'Aloco!',
      },
    },
    {
      level_number: 3,
      dish_name: 'Sauce Graine',
      city_name: 'Bouaké',
      zone_name: 'Centre',
      required_ingredients: ['Graine', 'Poulet', 'Aubergine', 'Gombo', 'Piment'],
      market_budget: 150,
      market_rows: 7,
      market_cols: 8,
      kitchen_rows: 6,
      kitchen_cols: 7,
      target_dishes: 4,
      stars_1_threshold: 2000,
      stars_2_threshold: 3000,
      stars_3_threshold: 4000,
      mamie_challenge_type: 'rhythm_medium',
      metadata: {
        description: 'La sauce traditionnelle de Bouaké',
        difficulty: 'medium',
        unlock_message: 'Découvrez les saveurs du centre à Bouaké!',
      },
    },
    {
      level_number: 4,
      dish_name: 'Poulet Braisé',
      city_name: 'Yamoussoukro',
      zone_name: 'Capitale',
      required_ingredients: ['Poulet', 'Oignon', 'Tomate', 'Piment', 'Citron'],
      market_budget: 180,
      market_rows: 7,
      market_cols: 8,
      kitchen_rows: 6,
      kitchen_cols: 7,
      target_dishes: 5,
      stars_1_threshold: 2500,
      stars_2_threshold: 3500,
      stars_3_threshold: 4500,
      mamie_challenge_type: 'rhythm_medium',
      metadata: {
        description: 'Le poulet grillé de la capitale',
        difficulty: 'medium',
        unlock_message: 'Bienvenue dans la capitale politique!',
      },
    },
    {
      level_number: 5,
      dish_name: 'Foutou Sauce',
      city_name: 'Man',
      zone_name: 'Ouest',
      required_ingredients: ['Banane', 'Igname', 'Graine', 'Aubergine', 'Poisson'],
      market_budget: 200,
      market_rows: 7,
      market_cols: 8,
      kitchen_rows: 6,
      kitchen_cols: 7,
      target_dishes: 5,
      stars_1_threshold: 3000,
      stars_2_threshold: 4000,
      stars_3_threshold: 5000,
      mamie_challenge_type: 'rhythm_hard',
      metadata: {
        description: 'Le plat emblématique des montagnes de l\'Ouest',
        difficulty: 'hard',
        unlock_message: 'Explorez les saveurs de Man dans l\'Ouest montagneux!',
      },
    },
  ];

  for (const levelData of levels) {
    const existing = await levelConfigRepository.findOne({
      where: { level_number: levelData.level_number },
    });

    if (!existing) {
      const levelConfig = levelConfigRepository.create(levelData);
      await levelConfigRepository.save(levelConfig);
      console.log(`✅ Level ${levelData.level_number} seeded: ${levelData.dish_name}`);
    } else {
      console.log(`⏭️  Level ${levelData.level_number} already exists, skipping...`);
    }
  }

  console.log('🎉 Level configs seeding complete!');
}
