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

@Entity('level_progress')
@Index(['player_id', 'level_number'], { unique: true })
export class LevelProgress {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'int' })
  level_number: number;

  @Column({ type: 'int', default: 0 })
  stars_earned: number;

  @Column({ type: 'int', default: 0 })
  best_score: number;

  @Column({ type: 'int', default: 0 })
  times_played: number;

  @Column({ type: 'int', default: 0 })
  times_completed: number;

  @Column({ type: 'boolean', default: false })
  is_unlocked: boolean;

  @Column({ type: 'timestamp', nullable: true })
  first_completed_at: Date;

  @Column({ type: 'timestamp', nullable: true })
  last_played_at: Date;

  @CreateDateColumn()
  created_at: Date;

  @UpdateDateColumn()
  updated_at: Date;

  // Relations
  @ManyToOne(() => Player, (player) => player.level_progress)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
