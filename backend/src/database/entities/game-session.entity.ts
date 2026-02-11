import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  ManyToOne,
  JoinColumn,
  CreateDateColumn,
  UpdateDateColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';

@Entity('game_sessions')
@Index(['player_id', 'created_at'])
export class GameSession {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'int' })
  level_number: number;

  @Column({ type: 'enum', enum: ['market', 'kitchen', 'mamie'], nullable: true })
  stage: string;

  @Column({ type: 'int', nullable: true })
  market_budget_spent: number;

  @Column({ type: 'jsonb', nullable: true })
  ingredients_collected: Record<string, number>;

  @Column({ type: 'int', nullable: true })
  kitchen_score: number;

  @Column({ type: 'int', nullable: true })
  dishes_produced: number;

  @Column({ type: 'int', nullable: true })
  stars_earned: number;

  @Column({ type: 'enum', enum: ['in_progress', 'completed', 'failed', 'abandoned'] })
  status: string;

  @Column({ type: 'timestamp', nullable: true })
  started_at: Date;

  @Column({ type: 'timestamp', nullable: true })
  completed_at: Date;

  @Column({ type: 'int', nullable: true })
  duration_seconds: number;

  @CreateDateColumn()
  created_at: Date;

  @UpdateDateColumn()
  updated_at: Date;

  // Relations
  @ManyToOne(() => Player, (player) => player.game_sessions)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
