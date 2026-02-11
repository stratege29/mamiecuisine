import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  CreateDateColumn,
  UpdateDateColumn,
  Index,
} from 'typeorm';

@Entity('level_configs')
@Index(['level_number'], { unique: true })
export class LevelConfig {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'int' })
  level_number: number;

  @Column({ type: 'text' })
  dish_name: string;

  @Column({ type: 'text' })
  city_name: string;

  @Column({ type: 'text' })
  zone_name: string;

  @Column({ type: 'text', array: true })
  required_ingredients: string[]; // ["tomate", "oignon", "ail"]

  @Column({ type: 'int' })
  market_budget: number;

  @Column({ type: 'int' })
  market_rows: number; // 8 for market

  @Column({ type: 'int' })
  market_cols: number; // 7 for market

  @Column({ type: 'int' })
  kitchen_rows: number; // 7 for kitchen

  @Column({ type: 'int' })
  kitchen_cols: number; // 6 for kitchen

  @Column({ type: 'int' })
  target_dishes: number;

  @Column({ type: 'int' })
  stars_1_threshold: number;

  @Column({ type: 'int' })
  stars_2_threshold: number;

  @Column({ type: 'int' })
  stars_3_threshold: number;

  @Column({ type: 'text', nullable: true })
  mamie_challenge_type: string; // "time_limit", "no_specials", "perfect_score"

  @Column({ type: 'jsonb', nullable: true })
  metadata: Record<string, any>;

  @CreateDateColumn()
  created_at: Date;

  @UpdateDateColumn()
  updated_at: Date;
}
