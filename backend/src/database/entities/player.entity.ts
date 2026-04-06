import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  CreateDateColumn,
  UpdateDateColumn,
  OneToMany,
  OneToOne,
} from 'typeorm';
import { LevelProgress } from './level-progress.entity';
import { Transaction } from './transaction.entity';
import { GameSession } from './game-session.entity';
import { Inventory } from './inventory.entity';
import { DailyReward } from './daily-reward.entity';

@Entity('players')
export class Player {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ unique: true })
  firebase_uid: string;

  @Column({ nullable: true })
  display_name: string;

  @Column({ nullable: true })
  avatar_id: string;

  @Column({ type: 'int', default: 500 })
  cauris_balance: number;

  @Column({ type: 'int', default: 1 })
  current_level: number;

  @Column({ type: 'int', default: 0 })
  total_stars: number;

  @Column({ type: 'int', default: 0 })
  total_score: number;

  @Column({ type: 'int', default: 0 })
  games_played: number;

  @Column({ type: 'int', default: 0 })
  games_won: number;

  @Column({ type: 'enum', enum: ['guest', 'google', 'facebook', 'apple'] })
  auth_provider: string;

  @Column({ type: 'text', nullable: true })
  device_id: string;

  @Column({ type: 'text', nullable: true })
  last_ip: string;

  @Column({ type: 'timestamp', nullable: true })
  last_login_at: Date;

  // Anti-cheat fields (Sprint 15)
  @Column({ type: 'int', default: 0 })
  cheat_score: number;

  @Column({ type: 'boolean', default: false })
  is_banned: boolean;

  // Credit Mamie cooldown (Sprint 15)
  @Column({ type: 'timestamp', nullable: true })
  last_credit_mamie_at: Date;

  // VIP (Sprint 17)
  @Column({ type: 'boolean', default: false })
  is_vip: boolean;

  @Column({ type: 'timestamp', nullable: true })
  vip_expires_at: Date;

  @Column({ type: 'timestamp', nullable: true })
  vip_started_at: Date;

  @Column({ type: 'text', nullable: true })
  vip_platform: string; // 'google_play' | 'app_store' | 'cinetpay'

  // Social (Sprint 16)
  @Column({ type: 'text', unique: true, nullable: true })
  friend_code: string;

  @Column({ type: 'text', unique: true, nullable: true })
  facebook_id: string;

  @Column({ type: 'int', default: 5 })
  lives: number;

  @Column({ type: 'timestamp', nullable: true })
  last_life_regen_at: Date;

  @CreateDateColumn()
  created_at: Date;

  @UpdateDateColumn()
  updated_at: Date;

  // Relations
  @OneToMany(() => LevelProgress, (progress) => progress.player)
  level_progress: LevelProgress[];

  @OneToMany(() => Transaction, (transaction) => transaction.player)
  transactions: Transaction[];

  @OneToMany(() => GameSession, (session) => session.player)
  game_sessions: GameSession[];

  @OneToOne(() => Inventory, (inventory) => inventory.player)
  inventory: Inventory;

  @OneToOne(() => DailyReward, (dailyReward) => dailyReward.player)
  daily_reward: DailyReward;
}
